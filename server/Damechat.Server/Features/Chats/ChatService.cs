using Damechat.Core.Characters;
using Damechat.Core.Chats;
using Damechat.Core.Personas;
using Damechat.Core.Prompts;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Features.Replies;
using Damechat.Server.Http;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Chats;

public sealed class ChatService(DamechatDatabase db, BranchService branchService, ReplyRunner replies)
{
    private const string FirstBranchName = "Main";

    public async Task<List<ChatListItem>> ListAsync(CancellationToken ct)
    {
        var chats = await (
            from chat in db.Chats
            join character in db.Characters on chat.CharacterId equals character.Id
            join avatar in db.CharacterAvatars on character.Id equals avatar.CharacterId into avatars
            from avatar in avatars.DefaultIfEmpty()
            orderby chat.UpdatedAt descending
            select new ChatRow(chat, character.Name, avatar.FileName)).ToListAsync(ct);

        var rows = await FindBranchesAsync(db.Branches, ct);

        // One tree for all chats, since paths never leave their chat.
        var splitChats = rows.Where(b => b.Branch.ParentBranchId is not null).Select(b => b.Branch.ChatId).ToHashSet();
        var tree = await db.Messages.Where(m => splitChats.Contains(m.ChatId)).ToTreeAsync(ct);
        var branches = rows.ToDictionary(b => b.Branch.Id, b => b.Branch);
        var rowsByChat = rows.ToLookup(b => b.Branch.ChatId);
        return
        [
            .. chats.Select(c => new ChatListItem(
                c.Chat.Id,
                c.Chat.Title,
                CharacterOf(c),
                [
                    .. rowsByChat[c.Chat.Id].Select(b =>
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
                c.Chat.UpdatedAt)),
        ];
    }

    public async Task<Result<ChatDto>> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await (
            from chat in db.Chats
            where chat.Id == id
            join character in db.Characters on chat.CharacterId equals character.Id
            join avatar in db.CharacterAvatars on character.Id equals avatar.CharacterId into avatars
            from avatar in avatars.DefaultIfEmpty()
            select new ChatRow(chat, character.Name, avatar.FileName)).SingleOrDefaultAsync(ct);

        if (row is null)
            return NotFound;

        var persona = row.Chat.PersonaId is { } personaId
            ? await (
                from found in db.Personas
                where found.Id == personaId
                join avatar in db.PersonaAvatars on found.Id equals avatar.PersonaId into avatars
                from avatar in avatars.DefaultIfEmpty()
                select new ParticipantDto(found.Id, found.Name, AvatarHttp.PersonaThumbnailUrl(found.Id, avatar.FileName))).SingleOrDefaultAsync(ct)
            : null;

        var rows = await FindBranchesAsync(db.Branches.Where(b => b.ChatId == id), ct);
        var cost = await db.Messages.Where(m => m.ChatId == id).SumAsync(m => m.Generation!.Cost, ct);
        var tree = await db.LoadTreeAsync(id, ct);
        var branches = rows.ToDictionary(b => b.Branch.Id, b => b.Branch);
        return new ChatDto(
            id,
            row.Chat.Title,
            CharacterOf(row),
            persona,
            row.Chat.PresetId,
            cost ?? 0,
            row.Chat.CreatedAt,
            row.Chat.UpdatedAt,
            [.. rows.Select(b => ToDto(b.Branch, b.Latest, branches, tree))]);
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
        if (await db.Characters.SingleOrDefaultAsync(c => c.Id == characterId, ct) is not { } character)
            return Error.NotFound("Character");

        var image = await db.CharacterAvatars.Where(a => a.CharacterId == characterId).Select(a => a.FileName).SingleOrDefaultAsync(ct);
        return new NewChatDto(
            new ParticipantDto(character.Id, character.Name, AvatarHttp.CharacterThumbnailUrl(character.Id, image)),
            ExpandGreetings(character, await FindPersonaAsync(personaId, ct)));
    }

    /// <summary>Saves a chat that has only its greetings. Returns its branch, for the first message to go into.</summary>
    public async Task<Result<Branch>> CreateAsync(int characterId, int greeting, int? personaId, int? presetId)
    {
        if (await db.Characters.SingleOrDefaultAsync(c => c.Id == characterId) is not { } character)
            return Error.NotFound("Character");

        var persona = await FindPersonaAsync(personaId);
        if (persona is null && personaId is not null)
            return Error.NotFound("Persona");

        var greetings = ExpandGreetings(character, persona);
        if (greetings.Count > 0 && (greeting < 0 || greeting >= greetings.Count))
            return Error.NotFound("Greeting");

        await using var transaction = await db.BeginTransactionAsync();
        var chat = new Chat { CharacterId = characterId, PersonaId = personaId, PresetId = presetId };
        await db.Chats.AddAsync(chat);

        // Alternates are ordered by id, so these have to be added in the greetings' order.
        var messages = greetings
            .Select(text => new Message { ChatId = chat.Id, Position = 1, Role = MessageRole.Assistant, Content = text })
            .ToList();
        await db.Messages.AddRangeAsync(messages);

        var branch = new Branch { ChatId = chat.Id, Name = FirstBranchName, HeadMessageId = messages.ElementAtOrDefault(greeting)?.Id };
        await db.Branches.AddAsync(branch);
        await transaction.CommitAsync();
        return branch;
    }

    public async Task<Result> RenameAsync(int id, string title)
        => await db.Chats.Where(c => c.Id == id).ExecuteUpdateAsync(set => set.Set(c => c.Title, title)) > 0
            ? new Ok()
            : NotFound;

    public async Task<Result> SetPersonaAsync(int id, int? personaId)
        => await db.Chats.Where(c => c.Id == id).ExecuteUpdateAsync(set => set.Set(c => c.PersonaId, personaId)) > 0
            ? new Ok()
            : NotFound;

    public async Task<Result> SetPresetAsync(int id, int? presetId)
        => await db.Chats.Where(c => c.Id == id).ExecuteUpdateAsync(set => set.Set(c => c.PresetId, presetId)) > 0
            ? new Ok()
            : NotFound;

    public async Task<Result> DeleteAsync(int id)
    {
        await replies.StopAsync(await db.Messages.Where(m => m.ChatId == id).Select(m => m.Id).ToListAsync());
        return await db.Chats.Where(c => c.Id == id).ExecuteDeleteAsync() > 0 ? new Ok() : NotFound;
    }

    private static Error NotFound => Error.NotFound("Chat");

    private static List<string> ExpandGreetings(Character character, Persona? persona)
        => [.. character.Greetings.Select(new Macros(character.Name, persona?.Name).Expand)];

    private async Task<Persona?> FindPersonaAsync(int? id, CancellationToken ct = default)
        => id is { } personaId ? await db.Personas.SingleOrDefaultAsync(p => p.Id == personaId, ct) : null;

    /// <summary>The latest text is the one before the head while that is empty: until a reply is finished, and for good if it failed.</summary>
    private Task<List<BranchRow>> FindBranchesAsync(IQueryable<Branch> branches, CancellationToken ct) => (
        from branch in branches
        join message in db.Messages on branch.HeadMessageId!.Value equals message.Id into heads
        from head in heads.DefaultIfEmpty()
        join message in db.Messages on head.ParentId!.Value equals message.Id into parents
        from parent in parents.DefaultIfEmpty()
        orderby branch.Id
        select new BranchRow(
            branch,
            head == null ? 0 : head.Position,
            (head.Content == "" ? parent.Content : head.Content).Substring(0, MessagePreview.Length))).ToListAsync(ct);

    private static ParticipantDto CharacterOf(ChatRow row)
        => new(row.Chat.CharacterId, row.CharacterName, AvatarHttp.CharacterThumbnailUrl(row.Chat.CharacterId, row.CharacterImage));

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

internal sealed record ChatRow(Chat Chat, string CharacterName, string? CharacterImage);

internal sealed record BranchRow(Branch Branch, int MessageCount, string? Latest);
