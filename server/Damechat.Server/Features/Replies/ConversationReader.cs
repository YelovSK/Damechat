using Damechat.Core.Chats;
using Damechat.Core.Prompts;
using Damechat.Server.Data;
using Damechat.Server.Features.Chats;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Replies;

public sealed class ConversationReader(DamechatDatabase db)
{
    /// <summary>The conversation up to and including <paramref name="messageId"/>, or an empty one for null.</summary>
    public async Task<Conversation> ReadAsync(int chatId, int? messageId, CancellationToken ct)
    {
        var settings = await db.Settings.SingleAsync(ct);
        var chat = await db.Chats.SingleAsync(c => c.Id == chatId, ct);
        var presetId = chat.PresetId ?? settings.DefaultPresetId;
        var preset = await db.Presets.SingleAsync(p => p.Id == presetId, ct);
        var character = await db.Characters.SingleAsync(c => c.Id == chat.CharacterId, ct);
        var persona = chat.PersonaId is { } personaId ? await db.Personas.SingleAsync(p => p.Id == personaId, ct) : null;
        var lore = await (
            from link in db.CharacterLorebooks
            where link.CharacterId == chat.CharacterId
            join entry in db.LoreEntries on link.LorebookId equals entry.LorebookId
            orderby entry.LorebookId, entry.Id
            select entry).ToListAsync(ct);

        var path = (await db.LoadTreeAsync(chatId, ct)).PathTo(messageId);
        var summary = await db.Summaries
            .OnMessages(path)
            .OrderByDescending(s => s.MessageId)
            .FirstOrDefaultAsync(ct);

        var unsummarized = summary is null ? path : path.Skip(path.IndexOf(summary.MessageId) + 1);
        var messages = await db.Messages
            .WithIds(unsummarized)
            .Where(m => m.Content != "")
            .OrderBy(m => m.Id)
            .Select(m => new ConversationMessage(
                m.Id,
                new PromptMessage(m.Role == MessageRole.User ? PromptRole.User : PromptRole.Assistant, m.Content)))
            .ToListAsync(ct);

        return new Conversation(settings, preset, character, persona, lore, summary?.Content, messages);
    }
}
