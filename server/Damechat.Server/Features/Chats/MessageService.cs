using Damechat.Core.Chats;
using Damechat.Core.Results;
using Damechat.Server.Data;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Chats;

public sealed class MessageService(DamechatDatabase db)
{
    /// <summary>All replies to the same message, this one included.</summary>
    public async Task<Result<List<MessageDto>>> GetAlternatesAsync(int id, CancellationToken ct)
    {
        if (await db.Messages.Where(m => m.Id == id).Select(m => (int?)m.ChatId).SingleOrDefaultAsync(ct) is not { } chatId)
            return Error.NotFound("Message");

        var tree = await db.LoadTreeAsync(chatId, ct);
        var alternates = await db.Messages.WithIds(tree.AlternatesOf(id)).OrderBy(m => m.Id).ToListAsync(ct);
        return alternates.Select(m => MessageDto.From(m, tree)).ToList();
    }

    public async Task<Result<string>> GetReasoningAsync(int id, CancellationToken ct)
        => await db.Messages.Where(m => m.Id == id).Select(m => m.Generation!.Reasoning).SingleOrDefaultAsync(ct) is { } reasoning
            ? reasoning
            : Error.NotFound("Reasoning");

    /// <summary>Changes the message itself, and so every branch that contains it.</summary>
    public async Task<Result> EditAsync(int id, string content)
    {
        if (await db.Messages.SingleOrDefaultAsync(m => m.Id == id) is not { } message)
            return Error.NotFound("Message");

        if (message.Status == MessageStatus.Generating)
            return Error.Conflict("This reply is still being written.");

        message.Content = content;
        await db.Messages.UpdateAsync(message);
        return new Ok();
    }

    public async Task<Result> EditSummaryAsync(int id, string content)
        => await db.Summaries.Where(s => s.Id == id).ExecuteUpdateAsync(set => set.Set(s => s.Content, content)) > 0
            ? new Ok()
            : Error.NotFound("Summary");

    /// <summary>The messages it covered go back into the prompt, or under the summary before it.</summary>
    public async Task<Result> DeleteSummaryAsync(int id)
        => await db.Summaries.Where(s => s.Id == id).ExecuteDeleteAsync() > 0 ? new Ok() : Error.NotFound("Summary");
}
