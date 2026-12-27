using System.ComponentModel.DataAnnotations;
using Damechat.Core.Settings;
using Damechat.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Settings;

public sealed record SettingsDto(
    string Instructions,
    string PostHistoryInstructions,
    string SummaryInstructions,
    [Range(0, 100)] int LoreScanMessages,
    [Range(1_000, int.MaxValue)] int? SummaryThresholdTokens,
    int? DefaultModelProfileId,
    int? SummaryModelProfileId,
    int? DefaultPersonaId);

public static class SettingsEndpoints
{
    public static void MapSettings(this IEndpointRouteBuilder api)
    {
        var settings = api.MapGroup("/settings");

        settings.MapGet("/", async (DamechatDbContext db, CancellationToken ct) => ToDto(await db.Settings.SingleAsync(ct)));

        settings.MapPut("/", async (SettingsDto input, DamechatDbContext db) =>
        {
            var current = await db.Settings.SingleAsync();
            db.Entry(current).CurrentValues.SetValues(input);
            await db.SaveChangesAsync();
            return ToDto(current);
        });
    }

    private static SettingsDto ToDto(AppSettings settings) => new(
        settings.Instructions,
        settings.PostHistoryInstructions,
        settings.SummaryInstructions,
        settings.LoreScanMessages,
        settings.SummaryThresholdTokens,
        settings.DefaultModelProfileId,
        settings.SummaryModelProfileId,
        settings.DefaultPersonaId);
}
