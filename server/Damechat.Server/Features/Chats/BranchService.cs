using Damechat.Core.Chats;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Features.Replies;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Chats;

public sealed class BranchService(DamechatDbContext db, ReplyRunner replies)
{
    /// <summary>
    /// Leaves out what the path to <paramref name="after"/> has in common with the branch. Leaves out nothing if that
    /// message is null or gone.
    /// </summary>
    public async Task<Result<BranchHistory>> GetHistoryAsync(int id, int? after, CancellationToken ct)
    {
        if (await db.Branches.AsNoTracking().SingleOrDefaultAsync(b => b.Id == id, ct) is not { } branch)
            return NotFound;

        var tree = await db.LoadTreeAsync(branch.ChatId, ct);
        var path = tree.PathTo(branch.HeadMessageId);

        var shared = after is { } known && tree.Contains(known) ? tree.CommonAncestor(known, branch.HeadMessageId) : null;

        // Children are always created after their parent, so along a path id order is path order.
        var newIds = path.Where(messageId => shared is null || messageId > shared).ToList();
        var messages = await db.Messages.AsNoTracking().WithIds(newIds).OrderBy(m => m.Id).ToListAsync(ct);
        var summaries = await db.Summaries
            .OnMessages(path)
            .OrderBy(s => s.MessageId)
            .Select(s => new SummaryDto(s.Id, s.MessageId, s.Content))
            .ToListAsync(ct);

        return new BranchHistory(shared, [.. messages.Select(m => MessageDto.From(m, tree))], summaries);
    }

    public async Task<Result<int>> CreateAsync(int chatId, CreateBranchInput input)
    {
        if (!await db.Branches.AnyAsync(b => b.Id == input.ParentBranchId && b.ChatId == chatId))
            return NotFound;

        if (!await db.Messages.AnyAsync(m => m.Id == input.MessageId && m.ChatId == chatId))
            return Error.NotFound("Message");

        var branch = new Branch
        {
            ChatId = chatId,
            ParentBranchId = input.ParentBranchId,
            HeadMessageId = input.MessageId,
            Name = string.IsNullOrWhiteSpace(input.Name) ? null : input.Name,
        };

        db.Branches.Add(branch);
        await db.SaveChangesAsync();
        return branch.Id;
    }

    public async Task<Result> RenameAsync(int id, string name)
        => await db.Branches.Where(b => b.Id == id).ExecuteUpdateAsync(set => set.SetProperty(b => b.Name, name)) > 0
            ? new Ok()
            : NotFound;

    /// <summary>Switches the latest reply to one of its alternates.</summary>
    public async Task<Result> SwipeAsync(int id, int messageId)
    {
        if (await db.Branches.AsNoTracking().SingleOrDefaultAsync(b => b.Id == id) is not { } branch)
            return NotFound;

        var tree = await db.LoadTreeAsync(branch.ChatId);
        if (!tree.Contains(messageId))
            return Error.NotFound("Message");

        var alternates = tree.AlternatesOf(messageId);
        if (!tree.PathTo(branch.HeadMessageId).Any(alternates.Contains))
            return Error.Conflict("This reply isn't part of the branch.");

        // Clients don't wait for this before they send the next message. If that got here first, there is nothing left to switch.
        await db.Branches
            .Where(b => b.Id == id && alternates.Contains(b.HeadMessageId!.Value))
            .ExecuteUpdateAsync(set => set.SetProperty(b => b.HeadMessageId, messageId));
        return new Ok();
    }

    /// <summary>Deletes the branch and the messages that only it was using. Its own branches move up to its parent.</summary>
    public async Task<Result> DeleteAsync(int id)
    {
        if (await db.Branches.AsNoTracking().SingleOrDefaultAsync(b => b.Id == id) is not { } branch)
            return NotFound;

        var remainingHeads = await db.Branches
            .Where(b => b.ChatId == branch.ChatId && b.Id != id)
            .Select(b => b.HeadMessageId)
            .ToListAsync();

        if (remainingHeads.Count == 0)
            return Error.Conflict("This is the chat's only branch. Delete the chat instead.");

        var unused = (await db.LoadTreeAsync(branch.ChatId)).Unreachable(remainingHeads);
        await replies.StopAsync(unused);

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Branches
            .Where(b => b.ParentBranchId == id)
            .ExecuteUpdateAsync(set => set.SetProperty(b => b.ParentBranchId, branch.ParentBranchId));
        await db.Branches.Where(b => b.Id == id).ExecuteDeleteAsync();
        await db.Messages.WithIds(unused).ExecuteDeleteAsync();
        await transaction.CommitAsync();
        return new Ok();
    }

    /// <summary>
    /// Deletes a message, or an alternate of one, with everything after it.
    /// Refuses if that would take messages away from another branch.
    /// </summary>
    public async Task<Result> DeleteMessageAsync(int id, int messageId)
    {
        if (await db.Branches.FindAsync(id) is not { } branch)
            return NotFound;

        var tree = await db.LoadTreeAsync(branch.ChatId);
        if (!tree.Contains(messageId))
            return Error.NotFound("Message");

        var doomed = tree.Subtree(messageId);
        var others = await db.Branches.Where(b => b.ChatId == branch.ChatId && b.Id != id).ToListAsync();
        if (others.FirstOrDefault(b => b.HeadMessageId is { } head && doomed.Contains(head)) is { } other)
            return Error.Conflict($"The branch \"{other.Name ?? "Unnamed"}\" still uses this message. Delete that branch first.");

        await replies.StopAsync(doomed);

        await using var transaction = await db.Database.BeginTransactionAsync();
        if (branch.HeadMessageId is { } ownHead && doomed.Contains(ownHead))
        {
            var alternates = tree.AlternatesOf(messageId);
            var index = alternates.IndexOf(messageId);
            alternates.RemoveAt(index);
            branch.HeadMessageId = alternates.Count > 0 ? alternates[Math.Min(index, alternates.Count - 1)] : tree.ParentOf(messageId);
            await db.SaveChangesAsync();
        }

        await db.Messages.WithIds(doomed).ExecuteDeleteAsync();
        await transaction.CommitAsync();
        return new Ok();
    }

    private static Error NotFound => Error.NotFound("Branch");
}
