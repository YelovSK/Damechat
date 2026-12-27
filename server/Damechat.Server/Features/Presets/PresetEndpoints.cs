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
    string SummaryInstructions = "");

public static class PresetEndpoints
{
    public static void MapPresets(this IEndpointRouteBuilder api)
    {
        var presets = api.MapGroup("/presets");

        presets.MapGet("/", (DamechatDbContext db, CancellationToken ct) =>
            db.Presets.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct));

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

        presets.MapDelete("/{id:int}", async (int id, DamechatDbContext db) =>
        {
            if (await db.Settings.AnyAsync(s => s.DefaultPresetId == id))
                return IsDefault.ToHttp();

            return await db.Presets.Where(p => p.Id == id).ExecuteDeleteAsync() > 0 ? Results.NoContent() : NotFound.ToHttp();
        });
    }

    private static Result NotFound => Error.NotFound("Preset");
    private static Result IsDefault => Error.Conflict("This is the default preset. Make another one the default first.");

    private static async Task<Preset> SaveAsync(DamechatDbContext db, Preset preset, PresetInput input)
    {
        db.Entry(preset).CurrentValues.SetValues(input);
        await db.SaveChangesAsync();
        return preset;
    }
}
