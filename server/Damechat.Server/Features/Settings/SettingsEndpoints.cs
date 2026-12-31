using System.ComponentModel.DataAnnotations;
using Damechat.Server.Data;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Settings;

public sealed record SettingsDto(
    [Range(0, 100)] int LoreScanMessages,
    [Range(1_000, int.MaxValue)] int? SummaryThresholdTokens,
    int? SummaryModelProfileId);

public static class SettingsEndpoints
{
    public static void MapSettings(this IEndpointRouteBuilder api)
    {
        var settings = api.MapGroup("/settings");

        settings.MapGet("/", (DamechatDatabase db, CancellationToken ct) =>
            db.Settings.Select(s => new SettingsDto(s.LoreScanMessages, s.SummaryThresholdTokens, s.SummaryModelProfileId)).SingleAsync(ct));

        settings.MapPut("/", async (SettingsDto input, DamechatDatabase db) =>
        {
            await db.Settings.ExecuteUpdateAsync(set => set
                .Set(s => s.LoreScanMessages, input.LoreScanMessages)
                .Set(s => s.SummaryThresholdTokens, input.SummaryThresholdTokens)
                .Set(s => s.SummaryModelProfileId, input.SummaryModelProfileId));
            return input;
        });
    }
}
