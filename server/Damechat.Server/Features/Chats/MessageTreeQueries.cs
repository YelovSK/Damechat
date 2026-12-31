using Damechat.Core.Chats;
using Damechat.Server.Data;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Chats;

public static class MessageTreeQueries
{
    public static Task<MessageTree> LoadTreeAsync(this DamechatDatabase db, int chatId, CancellationToken ct = default)
        => db.Messages.Where(m => m.ChatId == chatId).ToTreeAsync(ct);

    public static async Task<MessageTree> ToTreeAsync(this IQueryable<Message> messages, CancellationToken ct)
        => new(await messages.Select(m => new MessageNode(m.Id, m.ParentId, m.Role, m.Position)).ToListAsync(ct));

    public static IQueryable<Message> WithIds(this IQueryable<Message> messages, IEnumerable<int> ids)
        => messages.Where(m => ids.Contains(m.Id));

    public static IQueryable<Summary> OnMessages(this IQueryable<Summary> summaries, IEnumerable<int> messageIds)
        => summaries.Where(s => messageIds.Contains(s.MessageId));
}
