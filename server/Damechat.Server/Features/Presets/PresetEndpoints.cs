using System.ComponentModel.DataAnnotations;
using Damechat.Core.Presets;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Http;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Presets;

public sealed record PresetInput(
    [Required] string Name,
    string Instructions = "",
    string PostHistoryInstructions = "",
    string ImpersonationInstructions = "",
    string SummaryInstructions = "");

public sealed record PresetDto(
    int Id,
    string Name,
    string Instructions,
    string PostHistoryInstructions,
    string ImpersonationInstructions,
    string SummaryInstructions,
    bool IsDefault);

public static class PresetEndpoints
{
    public static void MapPresets(this IEndpointRouteBuilder api)
    {
        var presets = api.MapGroup("/presets");

        presets.MapGet("/", (DamechatDbContext db, CancellationToken ct) =>
            ToDtos(db, db.Presets.OrderBy(p => p.Name)).ToListAsync(ct));

        presets.MapPost("/", (PresetInput input, DamechatDbContext db) =>
        {
            var preset = new Preset { Name = input.Name };
            db.Presets.Add(preset);
            return SaveAsync(db, preset, input);
        });

        presets.MapPut("/{id:int}", async (int id, PresetInput input, DamechatDbContext db) =>
            await db.Presets.FindAsync(id) is { } preset
                ? Results.Ok(await SaveAsync(db, preset, input))
                : NotFound.ToHttp());

        presets.MapPut("/{id:int}/default", async (int id, DamechatDbContext db) =>
        {
            await db.Settings.ExecuteUpdateAsync(set => set.SetProperty(s => s.DefaultPresetId, id));
            return Results.NoContent();
        });

        presets.MapDelete("/{id:int}", async (int id, DamechatDbContext db) =>
        {
            if (await db.Settings.AnyAsync(s => s.DefaultPresetId == id))
                return IsDefault.ToHttp();

            return await db.Presets.Where(p => p.Id == id).ExecuteDeleteAsync() > 0 ? Results.NoContent() : NotFound.ToHttp();
        });
    }

    private static Result NotFound => Error.NotFound("Preset");
    private static Result IsDefault => Error.Conflict("This is the default preset. Make another one the default first.");

    private static async Task<PresetDto> SaveAsync(DamechatDbContext db, Preset preset, PresetInput input)
    {
        db.Entry(preset).CurrentValues.SetValues(input);
        await db.SaveChangesAsync();
        return await ToDtos(db, db.Presets.Where(p => p.Id == preset.Id)).SingleAsync();
    }

    private static IQueryable<PresetDto> ToDtos(DamechatDbContext db, IQueryable<Preset> presets)
        => presets.Select(p => new PresetDto(
            p.Id,
            p.Name,
            p.Instructions,
            p.PostHistoryInstructions,
            p.ImpersonationInstructions,
            p.SummaryInstructions,
            db.Settings.Any(s => s.DefaultPresetId == p.Id)));
}
