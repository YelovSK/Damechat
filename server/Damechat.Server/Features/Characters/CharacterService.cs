using Damechat.Core.Characters;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Characters;

public sealed class CharacterService(DamechatDbContext db)
{
    public Task<List<CharacterListItem>> ListAsync(CancellationToken ct)
        => db.Characters
            .OrderBy(c => c.Name)
            .Select(c => new CharacterListItem(c.Id, c.Name, c.Avatar != null, c.UpdatedAt))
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

        db.Characters.Add(character);
        await db.SaveChangesAsync();
        return await ToDtoAsync(character);
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var chats = await db.Chats.CountAsync(c => c.CharacterId == id);
        if (chats > 0)
            return Error.Conflict($"This character still has {chats} chat(s). Delete those first.");

        return await db.Characters.Where(c => c.Id == id).ExecuteDeleteAsync() > 0 ? new Ok() : NotFound;
    }

    public async Task<Result<CharacterAvatar>> GetAvatarAsync(int id, CancellationToken ct)
        => await db.Avatars.AsNoTracking().SingleOrDefaultAsync(a => a.CharacterId == id, ct) is { } avatar
            ? avatar
            : Error.NotFound("Avatar");

    public async Task<Result> SetAvatarAsync(int id, byte[] image)
    {
        if (ImageFormat.Detect(image) is not { } contentType)
            return Error.Invalid("The avatar has to be a PNG, JPEG or WebP image.");

        var character = await db.Characters.Include(c => c.Avatar).SingleOrDefaultAsync(c => c.Id == id);
        if (character is null)
            return NotFound;

        character.Avatar ??= new CharacterAvatar { ContentType = contentType, Data = image };
        character.Avatar.ContentType = contentType;
        character.Avatar.Data = image;
        character.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return new Ok();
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
        await db.Avatars.AnyAsync(a => a.CharacterId == character.Id),
        character.UpdatedAt);
}
