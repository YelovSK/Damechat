using Damechat.Core.Chats;
using Damechat.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Chats;

public static class MessageTreeQueries
{
    public static Task<MessageTree> LoadTreeAsync(this DamechatDbContext db, int chatId, CancellationToken ct = default)
        => db.Messages.Where(m => m.ChatId == chatId).ToTreeAsync(ct);

    public static async Task<MessageTree> ToTreeAsync(this IQueryable<Message> messages, CancellationToken ct)
        => new(await messages.Select(m => new MessageNode(m.Id, m.ParentId, m.Role, m.Position)).ToListAsync(ct));

    // EF.Parameter sends the ids as one JSON parameter. A path can have more messages than SQLite allows parameters.
    public static IQueryable<Message> WithIds(this IQueryable<Message> messages, IEnumerable<int> ids)
    {
        var list = ids.ToList();
        return messages.Where(m => EF.Parameter(list).Contains(m.Id));
    }

    public static IQueryable<Summary> OnMessages(this IQueryable<Summary> summaries, IEnumerable<int> messageIds)
    {
        var list = messageIds.ToList();
        return summaries.Where(s => EF.Parameter(list).Contains(s.MessageId));
    }
}
