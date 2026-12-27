using Damechat.Core.Chats.Import;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Http;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Chats;

/// <param name="Known">Chats that were left alone because they had been imported before.</param>
public sealed record ImportedChats(int Chats, int Branches, int Known);

public sealed class ChatImportService(DamechatDbContext db)
{
    public async Task<Result<ImportedChats>> ImportAsync(int characterId, IFormFileCollection files, CancellationToken ct)
    {
        if (await db.Characters.FindAsync([characterId], ct) is not { } character)
            return Error.NotFound("Character");

        var read = new List<SillyTavernChat>();
        foreach (var file in files)
        {
            await using var stream = file.OpenReadStream();
            if (SillyTavernChat.Read(file.FileName, await stream.ReadFileAsync(ct)) is not { } chat)
                return Error.Invalid($"{file.FileName} isn't a SillyTavern chat. Nothing was imported.");

            read.Add(chat);
        }

        var merged = ChatMerger.Merge(read, character, await db.Personas.ToListAsync(ct));
        var known = await db.Chats.Where(c => c.CharacterId == characterId).Select(c => c.CreatedAt).ToHashSetAsync(ct);
        var added = merged.Where(chat => !known.Contains(chat.CreatedAt)).ToList();

        db.Chats.AddRange(added);
        await db.SaveChangesAsync(ct);
        return new ImportedChats(added.Count, added.Sum(chat => chat.Branches.Count), merged.Count - added.Count);
    }
}
