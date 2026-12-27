using Damechat.Core.Chats;
using Damechat.Core.Prompts;
using Damechat.Server.Data;
using Damechat.Server.Features.Chats;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Replies;

public sealed class ConversationReader(DamechatDbContext db)
{
    /// <summary>The conversation up to and including <paramref name="messageId"/>, or an empty one for null.</summary>
    public async Task<Conversation> ReadAsync(int chatId, int? messageId, CancellationToken ct)
    {
        var settings = await db.Settings.AsNoTracking().Include(s => s.DefaultPreset).SingleAsync(ct);
        var chat = await db.Chats
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.Persona)
            .Include(c => c.Preset)
            .Include(c => c.Character!.Lorebooks).ThenInclude(b => b.Entries)
            .SingleAsync(c => c.Id == chatId, ct);

        var path = (await db.LoadTreeAsync(chatId, ct)).PathTo(messageId);
        var summary = await db.Summaries
            .AsNoTracking()
            .OnMessages(path)
            .OrderByDescending(s => s.MessageId)
            .FirstOrDefaultAsync(ct);

        var unsummarized = summary is null ? path : path.Skip(path.IndexOf(summary.MessageId) + 1);
        var messages = await db.Messages
            .WithIds(unsummarized)
            .Where(m => m.Content != "")
            .OrderBy(m => m.Id)
            .Select(m => new { m.Id, m.Role, m.Content })
            .ToListAsync(ct);

        return new Conversation(settings, chat.Preset ?? settings.DefaultPreset!, chat.Character!, chat.Persona, summary?.Content,
        [
            .. messages.Select(m => new ConversationMessage(
                m.Id,
                new PromptMessage(m.Role == MessageRole.User ? PromptRole.User : PromptRole.Assistant, m.Content))),
        ]);
    }
}
