using System.Net;
using Damechat.Core.Usage;
using Damechat.Server.Data;
using Damechat.Server.Features.Usage;
using Microsoft.Extensions.DependencyInjection;

namespace Damechat.Tests.Api;

public class UsageTests : ApiTest
{
    [Fact]
    public async Task UsageOutlivesItsChat()
    {
        var chat = await CreateChatAsync("Hi.");
        await SendMessageAsync(chat.Branches[0].Id, "One", await CreateProfileAsync("a"), await CreateProfileAsync("b"));

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/chats/{chat.Id}");

        var usage = (await GetAsync<List<DailyUsage>>("/usage?utcOffset=0")).OrderBy(day => day.Model).ToList();
        Assert.Equal(["a", "b"], usage.Select(day => day.Model));
        Assert.Equal((1, 10, 8, 5, 2, 0.01),
            (usage[0].Requests, usage[0].PromptTokens, usage[0].CachedTokens, usage[0].CompletionTokens, usage[0].ReasoningTokens, usage[0].Cost));
    }

    [Fact]
    public async Task DaysBeginWhenTheUsersDo()
    {
        await AddAsync(new DateTime(2026, 5, 1, 22, 30, 0, DateTimeKind.Utc));
        await AddAsync(new DateTime(2026, 5, 2, 12, 0, 0, DateTimeKind.Utc));

        var inUtc = await GetAsync<List<DailyUsage>>("/usage?utcOffset=0&from=2026-05-02");
        var inPrague = await GetAsync<List<DailyUsage>>("/usage?utcOffset=120&from=2026-05-02");

        Assert.Equal((new DateOnly(2026, 5, 2), 1), (inUtc.Single().Date, inUtc[0].Requests));
        Assert.Equal((new DateOnly(2026, 5, 2), 2), (inPrague.Single().Date, inPrague[0].Requests));
    }

    private async Task AddAsync(DateTime at)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DamechatDbContext>();
        db.UsageRecords.Add(new UsageRecord { CreatedAt = at, Model = "a", PromptTokens = 1, CompletionTokens = 1 });
        await db.SaveChangesAsync();
    }
}
