using Damechat.Core.Chats;
using Damechat.Core.Connections;
using Damechat.Core.Prompts;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Features.Chats;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Replies;

public sealed class ReplyService(DamechatDatabase db, ReplyRunner runner, ConversationReader conversations, ProfilePicker picker, ChatService chats)
{
    /// <summary>Creates a chat together with its first message. Returns its id.</summary>
    public async Task<Result<int>> StartChatAsync(StartChatInput input)
    {
        if (!(await picker.FindAsync(input.ModelProfileIds)).IsSuccess(out var profiles, out var error))
            return error;

        await using var transaction = await db.BeginTransactionAsync();
        if (!(await chats.CreateAsync(input.CharacterId, input.Greeting, input.PersonaId, input.PresetId)).IsSuccess(out var branch, out error))
            return error;

        var replies = await SaveMessageAsync(branch, await FindHeadAsync(branch), input.Content, profiles);
        await transaction.CommitAsync();
        Run(replies, profiles);
        return branch.ChatId;
    }

    /// <summary>Adds the user's message to the branch and starts one reply per profile.</summary>
    public async Task<Result<StartedReplies>> SendAsync(int branchId, SendInput input)
    {
        if (await db.Branches.SingleOrDefaultAsync(b => b.Id == branchId) is not { } branch)
            return BranchNotFound;

        var head = await FindHeadAsync(branch);
        if (input.After is { } after && after != head?.Id)
        {
            head = await FindAlternateAsync(head, after);
            if (head is null)
                return Error.Conflict("The chat has changed in the meantime. Reload the page and try again.");
        }

        if (head?.Status == MessageStatus.Generating)
            return StillWriting;

        if (!(await picker.FindAsync(input.ModelProfileIds)).IsSuccess(out var profiles, out var error))
            return error;

        return Run(await SaveMessageAsync(branch, head, input.Content, profiles), profiles);
    }

    /// <summary>Starts one more reply per profile to the user's latest message.</summary>
    public async Task<Result<StartedReplies>> ReplyAsync(int branchId, ReplyInput input)
    {
        if (await db.Branches.SingleOrDefaultAsync(b => b.Id == branchId) is not { } branch)
            return BranchNotFound;

        var head = await FindHeadAsync(branch);
        if (head?.Status == MessageStatus.Generating)
            return StillWriting;

        var target = head is { Role: MessageRole.Assistant, ParentId: { } parentId }
            ? await db.Messages.SingleAsync(m => m.Id == parentId)
            : head;

        if (target is not { Role: MessageRole.User })
            return Error.Invalid("There is no message to reply to yet.");

        if (!(await picker.FindAsync(input.ModelProfileIds)).IsSuccess(out var profiles, out var error))
            return error;

        return Run(await SaveRepliesAsync(branch, target, profiles), profiles);
    }

    public async Task<Result> StopAsync(int messageId)
    {
        await runner.StopAsync([messageId]);
        return new Ok();
    }

    /// <summary>What the model would be sent if it replied to the branch as it is now.</summary>
    public async Task<Result<Prompt>> PreviewPromptAsync(int branchId, int? profileId, CancellationToken ct)
    {
        if (await db.Branches.SingleOrDefaultAsync(b => b.Id == branchId, ct) is not { } branch)
            return BranchNotFound;

        if (!(await picker.FindAsync(profileId is { } id ? [id] : [])).IsSuccess(out var profiles, out var error))
            return error;

        var conversation = await conversations.ReadAsync(branch.ChatId, branch.HeadMessageId, ct);
        return conversation.BuildPrompt(profiles[0]);
    }

    private static Error BranchNotFound => Error.NotFound("Branch");

    private static Error StillWriting => Error.Conflict("The latest reply is still being written.");

    private async Task<Message?> FindHeadAsync(Branch branch)
        => branch.HeadMessageId is { } id ? await db.Messages.SingleAsync(m => m.Id == id) : null;

    private async Task<Message?> FindAlternateAsync(Message? reply, int id)
        => reply is { Role: MessageRole.Assistant }
            ? await db.Messages.SingleOrDefaultAsync(m =>
                m.Id == id && m.ChatId == reply.ChatId && m.ParentId == reply.ParentId && m.Role == MessageRole.Assistant)
            : null;

    /// <summary>Saves the user's next message with one empty reply per profile. Also names the chat and the branch if they have no name yet.</summary>
    private async Task<List<Message>> SaveMessageAsync(Branch branch, Message? head, string content, List<ModelProfile> profiles)
    {
        var message = new Message
        {
            ChatId = branch.ChatId,
            ParentId = head?.Id,
            Position = (head?.Position ?? 0) + 1,
            Role = MessageRole.User,
            Content = content.Trim(),
        };

        await using var transaction = await db.BeginTransactionAsync();
        await db.Messages.AddAsync(message);

        var title = ChatTitle.FromMessage(message.Content);
        await db.Branches.Where(b => b.Id == branch.Id && b.Name == null).ExecuteUpdateAsync(set => set.Set(b => b.Name, title));
        await db.Chats.Where(c => c.Id == branch.ChatId && c.Title == null).ExecuteUpdateAsync(set => set.Set(c => c.Title, title));

        var replies = await SaveRepliesAsync(branch, message, profiles);
        await transaction.CommitAsync();
        return replies;
    }

    /// <summary>Saves one empty reply per profile and moves the branch to the first.</summary>
    private async Task<List<Message>> SaveRepliesAsync(Branch branch, Message target, List<ModelProfile> profiles)
    {
        var replies = profiles
            .Select(profile => new Message
            {
                ChatId = branch.ChatId,
                ParentId = target.Id,
                Position = target.Position + 1,
                Role = MessageRole.Assistant,
                Status = MessageStatus.Generating,
                Generation = GenerationInfo.From(profile),
            })
            .ToList();

        await using var transaction = await db.BeginTransactionAsync();
        await db.Messages.AddRangeAsync(replies);

        var now = DateTime.UtcNow;
        var head = replies[0].Id;
        await db.Branches.Where(b => b.Id == branch.Id).ExecuteUpdateAsync(set => set.Set(b => b.HeadMessageId, head).Set(b => b.UpdatedAt, now));
        await db.Chats.Where(c => c.Id == branch.ChatId).ExecuteUpdateAsync(set => set.Set(c => c.UpdatedAt, now));
        await transaction.CommitAsync();
        return replies;
    }

    private StartedReplies Run(List<Message> replies, List<ModelProfile> profiles)
    {
        foreach (var (reply, profile) in replies.Zip(profiles))
            runner.Start(reply.Id, profile.Id);

        return new StartedReplies([.. replies.Select(reply => reply.Id)]);
    }
}
