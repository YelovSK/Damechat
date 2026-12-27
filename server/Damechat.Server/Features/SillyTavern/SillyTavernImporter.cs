using Damechat.Core.Characters;
using Damechat.Core.Chats;
using Damechat.Core.Chats.Import;
using Damechat.Core.Personas;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Http;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.SillyTavern;

/// <summary>What an import added. Anything that was there before is left alone, and chats the user never wrote in are left out.</summary>
/// <param name="UnreadableChats">Names of files that were skipped.</param>
public sealed record ImportSummary(bool IsNewCharacter, int Chats, List<string> UnreadableChats);

public sealed class SillyTavernImporter(DamechatDbContext db, AvatarFiles avatarFiles)
{
    public async Task<Result<ImportSummary>> ImportAsync(IFormFile card, IReadOnlyList<IFormFile> chatFiles, CancellationToken ct)
    {
        var cardFile = await ReadAsync(card, ct);
        if (!CharacterCard.Read(cardFile).IsSuccess(out var imported, out var error))
            return Error.Invalid($"{card.FileName}: {error.Message}");

        var cardName = Path.GetFileNameWithoutExtension(card.FileName);
        var existing = await FindExistingAsync(cardName, imported, ct);
        var character = existing ?? imported;
        character.SillyTavernFile = cardName;
        if (existing is null)
        {
            character.Avatar = avatarFiles.FromCard(cardFile);
            db.Characters.Add(character);
        }

        var files = new List<SillyTavernChat>();
        var unreadable = new List<string>();
        foreach (var file in chatFiles)
        {
            if (SillyTavernChat.Read(file.FileName, await ReadAsync(file, ct)) is { } chat)
                files.Add(chat);
            else
                unreadable.Add(file.FileName);
        }

        var known = await db.Chats.Where(c => c.CharacterId == character.Id).Select(c => c.CreatedAt).ToHashSetAsync(ct);
        var chats = ChatMerger.Merge(files, character, await PersonasForAsync(files, ct))
            .Where(chat => !known.Contains(chat.CreatedAt) && chat.Messages.Exists(message => message.Role == MessageRole.User))
            .ToList();

        // New ids follow the order in which things are added, and alternates are ordered by id. Adding the chats alone would
        // start with the messages that branches lead to.
        db.Messages.AddRange(chats.SelectMany(chat => chat.Messages));
        db.Chats.AddRange(chats);
        await db.SaveChangesAsync(ct);
        return new ImportSummary(existing is null, chats.Count, unreadable);
    }

    /// <summary>
    /// The character from an earlier import of the same file. Or one with the same content, since its card may have
    /// been imported on its own. The name alone says little: people keep several versions of a character.
    /// </summary>
    private async Task<Character?> FindExistingAsync(string cardName, Character card, CancellationToken ct)
    {
        var candidates = await db.Characters
            .Where(c => c.SillyTavernFile == cardName || (c.SillyTavernFile == null && c.Name == card.Name && c.Description == card.Description))
            .ToListAsync(ct);

        return candidates.Find(c => c.SillyTavernFile == cardName) ?? candidates.Find(c => c.Greetings.SequenceEqual(card.Greetings));
    }

    /// <summary>All personas, plus new ones for names that only the chats know. Those are saved once a chat uses them.</summary>
    private async Task<List<Persona>> PersonasForAsync(IEnumerable<SillyTavernChat> files, CancellationToken ct)
    {
        var personas = await db.Personas.ToListAsync(ct);
        var names = personas.Select(persona => persona.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        personas.AddRange(files.Select(file => file.UserName).OfType<string>().Where(names.Add).Select(name => new Persona { Name = name }));
        return personas;
    }

    private static async Task<byte[]> ReadAsync(IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return await stream.ReadFileAsync(ct);
    }
}
