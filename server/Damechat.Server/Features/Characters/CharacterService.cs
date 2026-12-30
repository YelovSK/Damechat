using Damechat.Core.Avatars;
using Damechat.Core.Characters;
using Damechat.Core.Prompts;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Features.Replies;
using Damechat.Server.Http;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Characters;

public sealed class CharacterService(DamechatDbContext db, AvatarFiles avatarFiles, ReplyRunner replies)
{
    private const int ListedDescriptionLength = 250;

    public Task<List<CharacterListItem>> ListAsync(CancellationToken ct)
        => db.Characters
            .OrderBy(c => c.Name)
            .Select(c => new CharacterListItem(
                c.Id,
                c.Name,
                new Macros(c.Name, null).Expand(c.Description.Substring(0, ListedDescriptionLength)),
                AvatarHttp.CharacterThumbnailUrl(c.Id, c.Avatar == null ? null : c.Avatar.FileName)))
            .ToListAsync(ct);

    public async Task<Result<CharacterDto>> GetAsync(int id)
        => await FindAsync(id) is { } character ? await ToDtoAsync(character) : NotFound;

    public async Task<CharacterDto> CreateAsync(CharacterInput input)
    {
        var character = new Character { Name = input.Name };
        db.Characters.Add(character);
        return await SaveAsync(character, input);
    }

    public async Task<Result<CharacterDto>> UpdateAsync(int id, CharacterInput input)
        => await FindAsync(id) is { } character ? await SaveAsync(character, input) : NotFound;

    public async Task<Result<CharacterDto>> ImportAsync(byte[] card)
    {
        if (!CharacterCard.Read(card).IsSuccess(out var character, out var error))
            return error;

        character.Avatar = avatarFiles.FromCard(card);
        db.Characters.Add(character);
        await db.SaveChangesAsync();
        return await ToDtoAsync(character);
    }

    /// <summary>Deletes the character with all of its chats.</summary>
    public async Task<Result> DeleteAsync(int id)
    {
        await replies.StopAsync(await db.Messages.Where(m => m.Chat!.CharacterId == id).Select(m => m.Id).ToListAsync());

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Chats.Where(c => c.CharacterId == id).ExecuteDeleteAsync();
        var image = await db.CharacterAvatars.Where(a => a.CharacterId == id).Select(a => a.FileName).SingleOrDefaultAsync();
        if (await db.Characters.Where(c => c.Id == id).ExecuteDeleteAsync() == 0)
            return NotFound;

        await transaction.CommitAsync();
        avatarFiles.Delete(image);
        return new Ok();
    }

    public async Task<Result> SetAvatarAsync(int id, byte[] image)
    {
        var character = await db.Characters.Include(c => c.Avatar).SingleOrDefaultAsync(c => c.Id == id);
        if (character is null)
            return NotFound;

        var oldImage = character.Avatar?.FileName;
        character.Avatar ??= new CharacterAvatar();
        var result = avatarFiles.Replace(character.Avatar, image);
        if (result is Ok)
        {
            await db.SaveChangesAsync();
            avatarFiles.Delete(oldImage);
        }

        return result;
    }

    private static Error NotFound => Error.NotFound("Character");

    private Task<Character?> FindAsync(int id)
        => db.Characters.Include(c => c.Lorebooks).SingleOrDefaultAsync(c => c.Id == id);

    private async Task<CharacterDto> SaveAsync(Character character, CharacterInput input)
    {
        character.Name = input.Name;
        character.Description = input.Description;
        character.Personality = input.Personality;
        character.Scenario = input.Scenario;
        character.ExampleDialogue = input.ExampleDialogue;
        character.Instructions = input.Instructions;
        character.PostHistoryInstructions = input.PostHistoryInstructions;
        character.CreatorNotes = input.CreatorNotes;
        character.Greetings = input.Greetings;
        character.Lorebooks = await db.Lorebooks.Where(b => input.LorebookIds.Contains(b.Id)).ToListAsync();
        character.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return await ToDtoAsync(character);
    }

    private async Task<CharacterDto> ToDtoAsync(Character character) => new(
        character.Id,
        character.Name,
        character.Description,
        character.Personality,
        character.Scenario,
        character.ExampleDialogue,
        character.Instructions,
        character.PostHistoryInstructions,
        character.CreatorNotes,
        character.Greetings,
        [.. character.Lorebooks.Select(b => b.Id)],
        AvatarHttp.CharacterUrl(character.Id, await db.CharacterAvatars
            .Where(a => a.CharacterId == character.Id)
            .Select(a => a.FileName)
            .SingleOrDefaultAsync()));
}
