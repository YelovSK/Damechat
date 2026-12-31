using System.ComponentModel.DataAnnotations;
using Damechat.Core.Lore;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Http;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Lorebooks;

public sealed record LoreEntryDto(
    string Content,
    List<string> Keys,
    string Title = "",
    bool IsConstant = false,
    bool IsEnabled = true);

public sealed record LorebookInput([Required] string Name, List<LoreEntryDto> Entries);

public sealed record LorebookDto(int Id, string Name, List<LoreEntryDto> Entries);

public sealed record LorebookListItem(int Id, string Name, int EntryCount);

public static class LorebookEndpoints
{
    public static void MapLorebooks(this IEndpointRouteBuilder api)
    {
        var lorebooks = api.MapGroup("/lorebooks");

        lorebooks.MapGet("/", (DamechatDatabase db, CancellationToken ct) =>
            db.Lorebooks.OrderBy(b => b.Name).Select(b => new LorebookListItem(b.Id, b.Name, db.LoreEntries.Count(e => e.LorebookId == b.Id))).ToListAsync(ct));

        lorebooks.MapGet("/{id:int}", async (int id, DamechatDatabase db) =>
            await db.Lorebooks.SingleOrDefaultAsync(b => b.Id == id) is { } lorebook
                ? Results.Ok(ToDto(lorebook, await db.LoreEntries.Where(e => e.LorebookId == id).OrderBy(e => e.SortOrder).ToListAsync()))
                : NotFound.ToHttp());

        lorebooks.MapPost("/", async (LorebookInput input, DamechatDatabase db) =>
        {
            var lorebook = ToLorebook(input);
            await db.AddLorebookAsync(lorebook);
            return ToDto(lorebook, lorebook.Entries);
        });

        lorebooks.MapPut("/{id:int}", async (int id, LorebookInput input, DamechatDatabase db) =>
        {
            var lorebook = ToLorebook(input, id);
            return await db.ReplaceLorebookAsync(lorebook) ? Results.Ok(ToDto(lorebook, lorebook.Entries)) : NotFound.ToHttp();
        });

        lorebooks.MapDelete("/{id:int}", async (int id, DamechatDatabase db) =>
            await db.Lorebooks.Where(b => b.Id == id).ExecuteDeleteAsync() > 0 ? Results.NoContent() : NotFound.ToHttp());
    }

    private static Result NotFound => Error.NotFound("Lorebook");

    private static Lorebook ToLorebook(LorebookInput input, int id = 0) => new()
    {
        Id = id,
        Name = input.Name,
        Entries =
        [
            .. input.Entries.Select((entry, index) => new LoreEntry
            {
                Title = entry.Title,
                Content = entry.Content,
                Keys = entry.Keys,
                IsConstant = entry.IsConstant,
                IsEnabled = entry.IsEnabled,
                SortOrder = index,
            }),
        ],
    };

    private static LorebookDto ToDto(Lorebook lorebook, List<LoreEntry> entries) => new(lorebook.Id, lorebook.Name,
        [.. entries.Select(entry => new LoreEntryDto(entry.Content, entry.Keys, entry.Title, entry.IsConstant, entry.IsEnabled))]);
}
