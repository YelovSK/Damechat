using Damechat.Core.Chats;
using Damechat.Core.Connections;
using Damechat.Core.Prompts;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Features.Chats;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Replies;

public sealed class ReplyService(DamechatDbContext db, ReplyRunner runner, ConversationReader conversations, ChatService chats)
{
    /// <summary>Creates a chat together with its first message. Returns its id.</summary>
    public async Task<Result<int>> StartChatAsync(StartChatInput input)
    {
        if (!(await FindProfilesAsync(input.ModelProfileIds)).IsSuccess(out var profiles, out var error))
            return error;

        await using var transaction = await db.Database.BeginTransactionAsync();
        if (!(await chats.CreateAsync(input.CharacterId, input.Greeting, input.PersonaId, input.PresetId)).IsSuccess(out var branch, out error))
            return error;

        var replies = await SaveRepliesAsync(branch, NewUserMessage(branch, input.Content), profiles);
        await transaction.CommitAsync();
        Run(replies, profiles);
        return branch.ChatId;
    }

    /// <summary>Adds the user's message to the branch and starts one reply per profile.</summary>
    public async Task<Result<StartedReplies>> SendAsync(int branchId, SendInput input)
    {
        if (await FindBranchAsync(branchId) is not { } branch)
            return BranchNotFound;

        if (input.After is { } after && after != branch.HeadMessageId)
        {
            if (await FindAlternateAsync(branch.HeadMessage, after) is not { } alternate)
                return Error.Conflict("The chat has changed in the meantime. Reload the page and try again.");

            branch.HeadMessage = alternate;
        }

        if (branch.HeadMessage?.Status == MessageStatus.Generating)
            return StillWriting;

        if (!(await FindProfilesAsync(input.ModelProfileIds)).IsSuccess(out var profiles, out var error))
            return error;

        return Run(await SaveRepliesAsync(branch, NewUserMessage(branch, input.Content), profiles), profiles);
    }

    /// <summary>Starts one more reply per profile to the user's latest message.</summary>
    public async Task<Result<StartedReplies>> ReplyAsync(int branchId, ReplyInput input)
    {
        if (await FindBranchAsync(branchId) is not { } branch)
            return BranchNotFound;

        if (branch.HeadMessage?.Status == MessageStatus.Generating)
            return StillWriting;

        var target = branch.HeadMessage is { Role: MessageRole.Assistant, ParentId: { } parentId }
            ? await db.Messages.FindAsync(parentId)
            : branch.HeadMessage;

        if (target is not { Role: MessageRole.User })
            return Error.Invalid("There is no message to reply to yet.");

        if (!(await FindProfilesAsync(input.ModelProfileIds)).IsSuccess(out var profiles, out var error))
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
        if (await db.Branches.FindAsync([branchId], ct) is not { } branch)
            return BranchNotFound;

        if (!(await FindProfilesAsync(profileId is { } id ? [id] : [])).IsSuccess(out var profiles, out var error))
            return error;

        var conversation = await conversations.ReadAsync(branch.ChatId, branch.HeadMessageId, ct);
        return conversation.BuildPrompt(profiles[0]);
    }

    private static Error BranchNotFound => Error.NotFound("Branch");

    private static Error StillWriting => Error.Conflict("The latest reply is still being written.");

    private Task<Branch?> FindBranchAsync(int id)
        => db.Branches.Include(b => b.Chat).Include(b => b.HeadMessage).SingleOrDefaultAsync(b => b.Id == id);

    private async Task<Message?> FindAlternateAsync(Message? reply, int id)
        => reply is { Role: MessageRole.Assistant }
            ? await db.Messages.SingleOrDefaultAsync(m =>
                m.Id == id && m.ChatId == reply.ChatId && m.ParentId == reply.ParentId && m.Role == MessageRole.Assistant)
            : null;

    /// <summary>The profiles in the given order, repeats included, or the default one if none are given.</summary>
    private async Task<Result<List<ModelProfile>>> FindProfilesAsync(List<int> ids)
    {
        if (ids.Count == 0)
        {
            if (await db.Settings.Select(s => s.DefaultModelProfileId).SingleAsync() is not { } defaultId)
                return Error.Invalid("Pick a model, or set a default one in the settings.");

            ids = [defaultId];
        }

        var found = await db.ModelProfiles.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        return ids.All(found.ContainsKey) ? ids.Select(id => found[id]).ToList() : Error.NotFound("Model profile");
    }

    /// <summary>The user's next message in the branch, which it also names if it has no name yet.</summary>
    private static Message NewUserMessage(Branch branch, string content)
    {
        var message = new Message
        {
            ChatId = branch.ChatId,
            Parent = branch.HeadMessage,
            Position = (branch.HeadMessage?.Position ?? 0) + 1,
            Role = MessageRole.User,
            Content = content.Trim(),
        };

        var title = ChatTitle.FromMessage(message.Content);
        branch.Name ??= title;
        branch.Chat!.Title ??= title;
        return message;
    }

    /// <summary>Saves one empty reply per profile.</summary>
    private async Task<List<Message>> SaveRepliesAsync(Branch branch, Message target, List<ModelProfile> profiles)
    {
        var replies = profiles
            .Select(profile => new Message
            {
                ChatId = branch.ChatId,
                Parent = target,
                Position = target.Position + 1,
                Role = MessageRole.Assistant,
                Status = MessageStatus.Generating,
                Generation = GenerationInfo.From(profile),
            })
            .ToList();

        db.Messages.AddRange(replies);
        branch.HeadMessage = replies[0];
        branch.UpdatedAt = branch.Chat!.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return replies;
    }

    private StartedReplies Run(List<Message> replies, List<ModelProfile> profiles)
    {
        foreach (var (reply, profile) in replies.Zip(profiles))
            runner.Start(reply.Id, profile.Id);

        return new StartedReplies([.. replies.Select(reply => reply.Id)]);
    }
}
