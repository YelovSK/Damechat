using Damechat.Core.Avatars;
using Damechat.Core.Characters;
using Damechat.Core.Prompts;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Features.Lorebooks;
using Damechat.Server.Features.Replies;
using Damechat.Server.Http;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Characters;

public sealed class CharacterService(DamechatDatabase db, AvatarFiles avatarFiles, ReplyRunner replies)
{
    private const int ListedDescriptionLength = 250;

    public async Task<List<CharacterListItem>> ListAsync(CancellationToken ct)
    {
        var rows = await (
            from character in db.Characters
            join avatar in db.CharacterAvatars on character.Id equals avatar.CharacterId into avatars
            from avatar in avatars.DefaultIfEmpty()
            orderby character.Name
            select new CharacterRow(
                character.Id,
                character.Name,
                character.Description.Substring(0, ListedDescriptionLength),
                avatar.FileName)).ToListAsync(ct);

        return
        [
            .. rows.Select(row => new CharacterListItem(
                row.Id,
                row.Name,
                new Macros(row.Name, null).Expand(row.Description),
                AvatarHttp.CharacterThumbnailUrl(row.Id, row.Image))),
        ];
    }

    public async Task<Result<CharacterDto>> GetAsync(int id)
        => await FindAsync(id) is { } character ? await ToDtoAsync(character) : NotFound;

    public async Task<CharacterDto> CreateAsync(CharacterInput input)
    {
        var character = new Character { Name = input.Name };
        Apply(input, character);

        await using var transaction = await db.BeginTransactionAsync();
        await db.Characters.AddAsync(character);
        await SetLorebooksAsync(character.Id, input.LorebookIds);
        await transaction.CommitAsync();
        return await ToDtoAsync(character);
    }

    public async Task<Result<CharacterDto>> UpdateAsync(int id, CharacterInput input)
    {
        if (await FindAsync(id) is not { } character)
            return NotFound;

        Apply(input, character);
        character.UpdatedAt = DateTime.UtcNow;

        await using var transaction = await db.BeginTransactionAsync();
        await db.Characters.UpdateAsync(character);
        await SetLorebooksAsync(id, input.LorebookIds);
        await transaction.CommitAsync();
        return await ToDtoAsync(character);
    }

    public async Task<Result<CharacterDto>> ImportAsync(byte[] card)
    {
        if (!CharacterCard.Read(card).IsSuccess(out var character, out var error))
            return error;

        await AddAsync(character, avatarFiles.FromCard(card));
        return await ToDtoAsync(character);
    }

    /// <summary>Saves a new character together with its lorebooks.</summary>
    public async Task AddAsync(Character character, CharacterAvatar? avatar)
    {
        await using var transaction = await db.BeginTransactionAsync();
        await db.Characters.AddAsync(character);
        foreach (var lorebook in character.Lorebooks)
        {
            await db.AddLorebookAsync(lorebook);
            await db.CharacterLorebooks.AddAsync(new CharacterLorebook { CharacterId = character.Id, LorebookId = lorebook.Id });
        }

        if (avatar is not null)
        {
            avatar.CharacterId = character.Id;
            await db.CharacterAvatars.AddAsync(avatar);
        }

        await transaction.CommitAsync();
    }

    /// <summary>Deletes the character with all of its chats.</summary>
    public async Task<Result> DeleteAsync(int id)
    {
        await replies.StopAsync(await (
            from chat in db.Chats
            where chat.CharacterId == id
            join message in db.Messages on chat.Id equals message.ChatId
            select message.Id).ToListAsync());

        await using var transaction = await db.BeginTransactionAsync();
        await db.Chats.Where(c => c.CharacterId == id).ExecuteDeleteAsync();
        var image = await FindImageAsync(id);
        if (await db.Characters.Where(c => c.Id == id).ExecuteDeleteAsync() == 0)
            return NotFound;

        await transaction.CommitAsync();
        avatarFiles.Delete(image);
        return new Ok();
    }

    public async Task<Result> SetAvatarAsync(int id, byte[] image)
    {
        if (!await db.Characters.AnyAsync(c => c.Id == id))
            return NotFound;

        var avatar = new CharacterAvatar { CharacterId = id };
        var result = avatarFiles.Replace(avatar, image);
        if (result is Ok)
        {
            var oldImage = await FindImageAsync(id);
            await db.CharacterAvatars.UpsertAsync(avatar, conflict => conflict.OnConflict(a => a.CharacterId).DoUpdateAll());
            avatarFiles.Delete(oldImage);
        }

        return result;
    }

    private static Error NotFound => Error.NotFound("Character");

    private Task<Character?> FindAsync(int id)
        => db.Characters.SingleOrDefaultAsync(c => c.Id == id);

    private Task<string?> FindImageAsync(int id)
        => db.CharacterAvatars.Where(a => a.CharacterId == id).Select(a => a.FileName).SingleOrDefaultAsync();

    /// <summary>Leaves out lorebooks that no longer exist.</summary>
    private async Task SetLorebooksAsync(int id, List<int> lorebookIds)
    {
        var existing = await db.Lorebooks.Where(b => lorebookIds.Contains(b.Id)).Select(b => b.Id).ToListAsync();
        await db.CharacterLorebooks.Where(l => l.CharacterId == id).ExecuteDeleteAsync();
        await db.CharacterLorebooks.AddRangeAsync(existing.Select(lorebookId => new CharacterLorebook { CharacterId = id, LorebookId = lorebookId }));
    }

    private static void Apply(CharacterInput input, Character character)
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
        await db.CharacterLorebooks.Where(l => l.CharacterId == character.Id).Select(l => l.LorebookId).ToListAsync(),
        AvatarHttp.CharacterUrl(character.Id, await FindImageAsync(character.Id)));
}

internal sealed record CharacterRow(int Id, string Name, string Description, string? Image);
