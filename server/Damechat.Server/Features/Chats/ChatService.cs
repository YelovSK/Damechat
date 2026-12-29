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

public sealed class ChatService(DamechatDbContext db, BranchService branchService, ReplyRunner replies)
{
    private const string FirstBranchName = "Main";

    public async Task<List<ChatListItem>> ListAsync(CancellationToken ct)
    {
        var chats = await db.Chats
            .AsNoTracking()
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new
            {
                c.Id,
                c.Title,
                Character = new ParticipantDto(
                    c.CharacterId,
                    c.Character!.Name,
                    AvatarHttp.CharacterThumbnailUrl(c.CharacterId, c.Character.Avatar == null ? null : c.Character.Avatar.FileName)),
                Branches = c.Branches
                    .OrderBy(b => b.Id)
                    .Select(b => new
                    {
                        Branch = b,
                        MessageCount = b.HeadMessage == null ? 0 : b.HeadMessage.Position,
                        // A reply is empty until it's finished, and stays so if it failed.
                        Latest = (b.HeadMessage!.Content == "" ? b.HeadMessage.Parent!.Content : b.HeadMessage.Content).Substring(0, MessagePreview.Length),
                    })
                    .ToList(),
                c.UpdatedAt,
            })
            .ToListAsync(ct);

        // One tree for all chats, since paths never leave their chat.
        var tree = await db.Messages.Where(m => db.Branches.Where(b => b.ParentBranchId != null).Select(b => b.ChatId).Contains(m.ChatId)).ToTreeAsync(ct);
        var branches = chats.SelectMany(c => c.Branches).ToDictionary(b => b.Branch.Id, b => b.Branch);
        return
        [
            .. chats.Select(c => new ChatListItem(
                c.Id,
                c.Title,
                c.Character,
                [
                    .. c.Branches.Select(b =>
                    {
                        var fork = BranchFork.Of(b.Branch, branches, tree);
                        return new BranchListItem(
                            b.Branch.Id,
                            b.Branch.Name,
                            fork.ParentBranchId,
                            fork.Position,
                            b.MessageCount,
                            MessagePreview.From(b.Latest ?? ""),
                            b.Branch.UpdatedAt);
                    }),
                ],
                c.UpdatedAt)),
        ];
    }

    public async Task<Result<ChatDto>> GetAsync(int id, CancellationToken ct = default)
    {
        var chat = await db.Chats
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.PresetId,
                c.CreatedAt,
                c.UpdatedAt,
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
                Branches = c.Branches
                    .OrderBy(b => b.Id)
                    .Select(b => new
                    {
                        Branch = b,
                        // A reply is empty until it's finished, and stays so if it failed.
                        Latest = (b.HeadMessage!.Content == "" ? b.HeadMessage.Parent!.Content : b.HeadMessage.Content).Substring(0, MessagePreview.Length),
                    })
                    .ToList(),
            })
            .SingleOrDefaultAsync(ct);

        if (chat is null)
            return NotFound;

        var cost = await db.Messages.Where(m => m.ChatId == id).SumAsync(m => m.Generation!.Cost, ct);
        var tree = await db.LoadTreeAsync(id, ct);
        var branches = chat.Branches.ToDictionary(b => b.Branch.Id, b => b.Branch);
        return new ChatDto(
            chat.Id,
            chat.Title,
            chat.Character,
            chat.Persona,
            chat.PresetId,
            cost ?? 0,
            chat.CreatedAt,
            chat.UpdatedAt,
            [.. chat.Branches.Select(b => ToDto(b.Branch, b.Latest, branches, tree))]);
    }

    /// <summary>Opens a branch, or the one used last if none is given.</summary>
    public async Task<Result<OpenedChatDto>> OpenAsync(int id, int? branchId, CancellationToken ct)
    {
        if (!(await GetAsync(id, ct)).IsSuccess(out var chat, out var error))
            return error;

        var branch = branchId is null ? chat.Branches.MaxBy(b => b.UpdatedAt) : chat.Branches.SingleOrDefault(b => b.Id == branchId);
        if (branch is null)
            return Error.NotFound("Branch");

        if (!(await branchService.GetHistoryAsync(branch.Id, null, ct)).IsSuccess(out var history, out error))
            return error;

        return new OpenedChatDto(chat, branch.Id, history);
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

    private static BranchDto ToDto(Branch branch, string? latest, Dictionary<int, Branch> branches, MessageTree tree)
    {
        var fork = BranchFork.Of(branch, branches, tree);
        return new BranchDto(
            branch.Id,
            branch.Name,
            fork.ParentBranchId,
            fork.MessageId,
            fork.Position,
            branch.HeadMessageId,
            tree.PositionOf(branch.HeadMessageId),
            MessagePreview.From(latest ?? ""),
            branch.CreatedAt,
            branch.UpdatedAt);
    }
}
