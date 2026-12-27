using System.ComponentModel.DataAnnotations;
using Damechat.Core.Lore;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Http;
using Microsoft.EntityFrameworkCore;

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

        lorebooks.MapGet("/", (DamechatDbContext db, CancellationToken ct) =>
            db.Lorebooks.OrderBy(b => b.Name).Select(b => new LorebookListItem(b.Id, b.Name, b.Entries.Count)).ToListAsync(ct));

        lorebooks.MapGet("/{id:int}", async (int id, DamechatDbContext db) =>
            await FindAsync(db, id) is { } lorebook ? Results.Ok(ToDto(lorebook)) : NotFound.ToHttp());

        lorebooks.MapPost("/", async (LorebookInput input, DamechatDbContext db) =>
        {
            var lorebook = new Lorebook { Name = input.Name, Entries = ToEntries(input.Entries) };
            db.Lorebooks.Add(lorebook);
            await db.SaveChangesAsync();
            return ToDto(lorebook);
        });

        lorebooks.MapPut("/{id:int}", async (int id, LorebookInput input, DamechatDbContext db) =>
        {
            if (await FindAsync(db, id) is not { } lorebook)
                return NotFound.ToHttp();

            lorebook.Name = input.Name;
            lorebook.Entries = ToEntries(input.Entries);
            await db.SaveChangesAsync();
            return Results.Ok(ToDto(lorebook));
        });

        lorebooks.MapDelete("/{id:int}", async (int id, DamechatDbContext db) =>
            await db.Lorebooks.Where(b => b.Id == id).ExecuteDeleteAsync() > 0 ? Results.NoContent() : NotFound.ToHttp());
    }

    private static Result NotFound => Error.NotFound("Lorebook");

    private static Task<Lorebook?> FindAsync(DamechatDbContext db, int id)
        => db.Lorebooks.Include(b => b.Entries).SingleOrDefaultAsync(b => b.Id == id);

    private static List<LoreEntry> ToEntries(List<LoreEntryDto> entries) =>
    [
        .. entries.Select((entry, index) => new LoreEntry
        {
            Title = entry.Title,
            Content = entry.Content,
            Keys = entry.Keys,
            IsConstant = entry.IsConstant,
            IsEnabled = entry.IsEnabled,
            SortOrder = index,
        }),
    ];

    private static LorebookDto ToDto(Lorebook lorebook) => new(lorebook.Id, lorebook.Name,
    [
        .. lorebook.Entries
            .OrderBy(entry => entry.SortOrder)
            .Select(entry => new LoreEntryDto(entry.Content, entry.Keys, entry.Title, entry.IsConstant, entry.IsEnabled)),
    ]);
}
