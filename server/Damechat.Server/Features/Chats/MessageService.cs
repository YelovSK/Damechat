using Damechat.Core.Chats;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Chats;

public sealed class MessageService(DamechatDbContext db)
{
    public async Task<Result<MessageDto>> GetAsync(int id, CancellationToken ct)
        => await db.Messages.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id, ct) is { } message
            ? MessageDto.From(message, await db.LoadTreeAsync(message.ChatId, ct))
            : Error.NotFound("Message");

    public async Task<Result<string>> GetReasoningAsync(int id, CancellationToken ct)
        => await db.Messages.Where(m => m.Id == id).Select(m => m.Generation!.Reasoning).SingleOrDefaultAsync(ct) is { } reasoning
            ? reasoning
            : Error.NotFound("Reasoning");

    /// <summary>Changes the message itself, and so every branch that contains it.</summary>
    public async Task<Result> EditAsync(int id, string content)
    {
        if (await db.Messages.FindAsync(id) is not { } message)
            return Error.NotFound("Message");

        if (message.Status == MessageStatus.Generating)
            return Error.Conflict("This reply is still being written.");

        message.Content = content;
        await db.SaveChangesAsync();
        return new Ok();
    }

    public async Task<Result> EditSummaryAsync(int id, string content)
        => await db.Summaries.Where(s => s.Id == id).ExecuteUpdateAsync(set => set.SetProperty(s => s.Content, content)) > 0
            ? new Ok()
            : Error.NotFound("Summary");

    /// <summary>The messages it covered go back into the prompt, or under the summary before it.</summary>
    public async Task<Result> DeleteSummaryAsync(int id)
        => await db.Summaries.Where(s => s.Id == id).ExecuteDeleteAsync() > 0 ? new Ok() : Error.NotFound("Summary");
}
