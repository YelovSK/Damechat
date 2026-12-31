using Damechat.Server.Data;
using SQLite.Framework;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Usage;

/// <summary>Everything one model was used for on one day.</summary>
public sealed record DailyUsage(
    DateOnly Date,
    string Model,
    int Requests,
    long PromptTokens,
    long CachedTokens,
    long CompletionTokens,
    long ReasoningTokens,
    double Cost);

public static class UsageEndpoints
{
    public static void MapUsage(this IEndpointRouteBuilder api)
    {
        // Only the browser knows when the user's days begin, so it sends its offset from UTC in minutes.
        api.MapGet("/usage", (int utcOffset, DateOnly? from, DamechatDatabase db, CancellationToken ct) =>
        {
            var start = from?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddMinutes(-utcOffset);
            var offset = $"{utcOffset} minutes";
            // Both dates are text to SQLite, which is why the casts through object are fine.
            return db.UsageRecords
                .Where(u => start == null || u.CreatedAt >= start)
                .GroupBy(u => new { Date = SQLiteDateFunctions.Date((string)(object)u.CreatedAt, offset), u.Model })
                .Select(day => new DailyUsage(
                    (DateOnly)(object)day.Key.Date,
                    day.Key.Model,
                    day.Count(),
                    day.Sum(u => (long)u.PromptTokens),
                    day.Sum(u => (long)(u.CachedTokens ?? 0)),
                    day.Sum(u => (long)u.CompletionTokens),
                    day.Sum(u => (long)(u.ReasoningTokens ?? 0)),
                    day.Sum(u => u.Cost ?? 0)))
                .ToListAsync(ct);
        });
    }
}
