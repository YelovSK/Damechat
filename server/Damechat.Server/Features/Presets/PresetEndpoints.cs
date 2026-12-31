using System.ComponentModel.DataAnnotations;
using Damechat.Core.Presets;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Http;
using SQLite.Framework.Extensions;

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

        presets.MapGet("/", (DamechatDatabase db, CancellationToken ct) =>
            ToDtos(db, db.Presets.OrderBy(p => p.Name)).ToListAsync(ct));

        presets.MapPost("/", async (PresetInput input, DamechatDatabase db) =>
        {
            var preset = ToPreset(input);
            await db.Presets.AddAsync(preset);
            return await GetAsync(db, preset.Id);
        });

        presets.MapPut("/{id:int}", async (int id, PresetInput input, DamechatDatabase db) =>
            await db.Presets.UpdateAsync(ToPreset(input, id)) > 0
                ? Results.Ok(await GetAsync(db, id))
                : NotFound.ToHttp());

        presets.MapPut("/{id:int}/default", async (int id, DamechatDatabase db) =>
        {
            await db.Settings.ExecuteUpdateAsync(set => set.Set(s => s.DefaultPresetId, id));
            return Results.NoContent();
        });

        presets.MapDelete("/{id:int}", async (int id, DamechatDatabase db) =>
        {
            if (await db.Settings.AnyAsync(s => s.DefaultPresetId == id))
                return IsDefault.ToHttp();

            return await db.Presets.Where(p => p.Id == id).ExecuteDeleteAsync() > 0 ? Results.NoContent() : NotFound.ToHttp();
        });
    }

    private static Result NotFound => Error.NotFound("Preset");
    private static Result IsDefault => Error.Conflict("This is the default preset. Make another one the default first.");

    private static Preset ToPreset(PresetInput input, int id = 0) => new()
    {
        Id = id,
        Name = input.Name,
        Instructions = input.Instructions,
        PostHistoryInstructions = input.PostHistoryInstructions,
        ImpersonationInstructions = input.ImpersonationInstructions,
        SummaryInstructions = input.SummaryInstructions,
    };

    private static Task<PresetDto> GetAsync(DamechatDatabase db, int id)
        => ToDtos(db, db.Presets.Where(p => p.Id == id)).SingleAsync();

    private static IQueryable<PresetDto> ToDtos(DamechatDatabase db, IQueryable<Preset> presets)
        => presets.Select(p => new PresetDto(
            p.Id,
            p.Name,
            p.Instructions,
            p.PostHistoryInstructions,
            p.ImpersonationInstructions,
            p.SummaryInstructions,
            db.Settings.Any(s => s.DefaultPresetId == p.Id)));
}
