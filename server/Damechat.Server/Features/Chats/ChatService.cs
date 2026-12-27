using Damechat.Core.Characters;
using Damechat.Core.Chats;
using Damechat.Core.Personas;
using Damechat.Core.Prompts;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Features.Replies;
using Damechat.Server.Http;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Chats;

public sealed class ChatService(DamechatDbContext db, ReplyRunner replies)
{
    private const string FirstBranchName = "Main";

    public Task<List<ChatListItem>> ListAsync(CancellationToken ct)
        => db.Chats
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new ChatListItem(
                c.Id,
                c.Title,
                new ParticipantDto(
                    c.CharacterId,
                    c.Character!.Name,
                    AvatarHttp.CharacterThumbnailUrl(c.CharacterId, c.Character.Avatar == null ? null : c.Character.Avatar.FileName)),
                c.Branches
                    .OrderByDescending(b => b.UpdatedAt)
                    .Select(b => new BranchListItem(b.Id, b.Name, b.HeadMessage == null ? 0 : b.HeadMessage.Position))
                    .ToList(),
                c.UpdatedAt))
            .ToListAsync(ct);

    public async Task<Result<ChatDto>> GetAsync(int id, CancellationToken ct = default)
    {
        var chat = await db.Chats
            .AsNoTracking()
            .Include(c => c.Branches.OrderBy(b => b.Id))
            .SingleOrDefaultAsync(c => c.Id == id, ct);

        if (chat is null)
            return NotFound;

        var participants = await db.Chats
            .Where(c => c.Id == id)
            .Select(c => new
            {
                Character = new ParticipantDto(
                    c.CharacterId,
                    c.Character!.Name,
                    AvatarHttp.CharacterThumbnailUrl(c.CharacterId, c.Character.Avatar == null ? null : c.Character.Avatar.FileName)),
                Persona = c.Persona == null
                    ? null
                    : new ParticipantDto(
                        c.Persona.Id,
                        c.Persona.Name,
                        AvatarHttp.PersonaThumbnailUrl(c.Persona.Id, c.Persona.Avatar == null ? null : c.Persona.Avatar.FileName)),
            })
            .SingleAsync(ct);

        var cost = await db.Messages.Where(m => m.ChatId == id).SumAsync(m => m.Generation!.Cost, ct);
        var tree = await db.LoadTreeAsync(id, ct);
        var heads = chat.Branches.ToDictionary(b => b.Id, b => b.HeadMessageId);
        return new ChatDto(
            chat.Id,
            chat.Title,
            participants.Character,
            participants.Persona,
            chat.PresetId,
            cost ?? 0,
            chat.CreatedAt,
            chat.UpdatedAt,
            [.. chat.Branches.Select(branch => ToDto(branch, heads, tree))]);
    }

    public async Task<Result<NewChatDto>> GetNewAsync(int characterId, int? personaId, CancellationToken ct)
    {
        if (await db.Characters.AsNoTracking().Include(c => c.Avatar).SingleOrDefaultAsync(c => c.Id == characterId, ct) is not { } character)
            return Error.NotFound("Character");

        var persona = await db.Personas.AsNoTracking().SingleOrDefaultAsync(p => p.Id == personaId, ct);
        return new NewChatDto(
            new ParticipantDto(character.Id, character.Name, AvatarHttp.CharacterThumbnailUrl(character.Id, character.Avatar?.FileName)),
            [.. ExpandGreetings(character, persona)]);
    }

    /// <summary>Saves a chat that has only its greetings. Returns its branch, for the first message to go into.</summary>
    public async Task<Result<Branch>> CreateAsync(int characterId, int greeting, int? personaId, int? presetId)
    {
        if (await db.Characters.FindAsync(characterId) is not { } character)
            return Error.NotFound("Character");

        var persona = await db.Personas.FindAsync(personaId);
        if (persona is null && personaId is not null)
            return Error.NotFound("Persona");

        var chat = new Chat { Character = character, Persona = persona, PresetId = presetId };
        chat.Messages.AddRange(ExpandGreetings(character, persona).Select(text => new Message
        {
            Position = 1,
            Role = MessageRole.Assistant,
            Content = text,
        }));

        if (chat.Messages.Count > 0 && (greeting < 0 || greeting >= chat.Messages.Count))
            return Error.NotFound("Greeting");

        // Saved before the branch so that message ids, which alternates are ordered by, follow the greetings' order.
        db.Chats.Add(chat);
        await db.SaveChangesAsync();

        var branch = new Branch { Name = FirstBranchName, HeadMessage = chat.Messages.OrderBy(m => m.Id).ElementAtOrDefault(greeting) };
        chat.Branches.Add(branch);
        await db.SaveChangesAsync();
        return branch;
    }

    public async Task<Result> RenameAsync(int id, string title)
        => await db.Chats.Where(c => c.Id == id).ExecuteUpdateAsync(set => set.SetProperty(c => c.Title, title)) > 0
            ? new Ok()
            : NotFound;

    public async Task<Result> SetPersonaAsync(int id, int? personaId)
        => await db.Chats.Where(c => c.Id == id).ExecuteUpdateAsync(set => set.SetProperty(c => c.PersonaId, personaId)) > 0
            ? new Ok()
            : NotFound;

    public async Task<Result> SetPresetAsync(int id, int? presetId)
        => await db.Chats.Where(c => c.Id == id).ExecuteUpdateAsync(set => set.SetProperty(c => c.PresetId, presetId)) > 0
            ? new Ok()
            : NotFound;

    public async Task<Result> DeleteAsync(int id)
    {
        await replies.StopAsync(await db.Messages.Where(m => m.ChatId == id).Select(m => m.Id).ToListAsync());
        return await db.Chats.Where(c => c.Id == id).ExecuteDeleteAsync() > 0 ? new Ok() : NotFound;
    }

    private static Error NotFound => Error.NotFound("Chat");

    private static IEnumerable<string> ExpandGreetings(Character character, Persona? persona)
        => character.Greetings.Select(new Macros(character.Name, persona?.Name).Expand);

    private static BranchDto ToDto(Branch branch, Dictionary<int, int?> heads, MessageTree tree)
    {
        int? fork = branch.ParentBranchId is { } parent ? tree.CommonAncestor(branch.HeadMessageId, heads[parent]) : null;
        return new BranchDto(
            branch.Id,
            branch.Name,
            branch.ParentBranchId,
            fork,
            tree.PathTo(fork).Count,
            branch.HeadMessageId,
            tree.PathTo(branch.HeadMessageId).Count,
            branch.CreatedAt,
            branch.UpdatedAt);
    }
}
