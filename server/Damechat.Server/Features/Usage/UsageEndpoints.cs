using Damechat.Server.Data;
using Microsoft.EntityFrameworkCore;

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
        api.MapGet("/usage", (int utcOffset, DateOnly? from, DamechatDbContext db, CancellationToken ct) =>
            db.UsageRecords
                .Select(u => new { Date = DateOnly.FromDateTime(u.CreatedAt.AddMinutes(utcOffset)), Usage = u })
                .Where(u => from == null || u.Date >= from)
                .GroupBy(u => new { u.Date, u.Usage.Model })
                .Select(day => new DailyUsage(
                    day.Key.Date,
                    day.Key.Model,
                    day.Count(),
                    day.Sum(u => (long)u.Usage.PromptTokens),
                    day.Sum(u => (long)(u.Usage.CachedTokens ?? 0)),
                    day.Sum(u => (long)u.Usage.CompletionTokens),
                    day.Sum(u => (long)(u.Usage.ReasoningTokens ?? 0)),
                    day.Sum(u => u.Usage.Cost ?? 0)))
                .ToListAsync(ct));
    }
}
