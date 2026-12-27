using Damechat.Core.Chats;
using Damechat.Core.Connections;
using Damechat.Core.Prompts;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Replies;

public sealed class ReplyService(DamechatDbContext db, ReplyRunner runner, ConversationReader conversations)
{
    /// <summary>Adds the user's message to the branch and starts one reply per profile.</summary>
    public async Task<Result<StartedReplies>> SendAsync(int branchId, SendInput input)
    {
        if (await FindBranchAsync(branchId) is not { } branch)
            return BranchNotFound;

        if (branch.HeadMessage?.Status == MessageStatus.Generating)
            return Error.Conflict("The latest reply is still being written.");

        if (!(await FindProfilesAsync(input.ModelProfileIds)).IsSuccess(out var profiles, out var error))
            return error;

        var message = new Message
        {
            ChatId = branch.ChatId,
            Parent = branch.HeadMessage,
            Position = (branch.HeadMessage?.Position ?? 0) + 1,
            Role = MessageRole.User,
            Content = input.Content.Trim(),
        };

        var title = ChatTitle.FromMessage(message.Content);
        branch.Name ??= title;
        branch.Chat!.Title ??= title;
        return await StartAsync(branch, message, profiles);
    }

    /// <summary>Starts one more reply per profile to the user's latest message.</summary>
    public async Task<Result<StartedReplies>> ReplyAsync(int branchId, ReplyInput input)
    {
        if (await FindBranchAsync(branchId) is not { } branch)
            return BranchNotFound;

        var target = branch.HeadMessage is { Role: MessageRole.Assistant, ParentId: { } parentId }
            ? await db.Messages.FindAsync(parentId)
            : branch.HeadMessage;

        if (target is not { Role: MessageRole.User })
            return Error.Invalid("There is no message to reply to yet.");

        if (!(await FindProfilesAsync(input.ModelProfileIds)).IsSuccess(out var profiles, out var error))
            return error;

        return await StartAsync(branch, target, profiles);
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

    private Task<Branch?> FindBranchAsync(int id)
        => db.Branches.Include(b => b.Chat).Include(b => b.HeadMessage).SingleOrDefaultAsync(b => b.Id == id);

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

    private async Task<StartedReplies> StartAsync(Branch branch, Message target, List<ModelProfile> profiles)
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

        foreach (var (reply, profile) in replies.Zip(profiles))
            runner.Start(reply.Id, profile.Id);

        return new StartedReplies([.. replies.Select(reply => reply.Id)]);
    }
}
