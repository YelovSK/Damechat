using System.Net;
using Damechat.Server.Features.Usage;

namespace Damechat.Tests.Api;

public class ImpersonationTests : ApiTest
{
    private int _branch;

    public override async Task InitializeAsync() => _branch = (await CreateChatAsync("Hi.")).Branches[0].Id;

    [Fact]
    public async Task WritesTheUsersMessageWithoutSavingIt()
    {
        await CreateProfileAsync("a");
        var profile = await CreateProfileAsync("b");

        var events = await ImpersonateAsync(new { directions = "Be rude.", modelProfileId = profile });

        Assert.Equal("""
            data: {"text":"Hello","error":null}

            data: {"text":" from b","error":null}
            """.ReplaceLineEndings("\n"), events.TrimEnd());
        Assert.EndsWith("Be rude.", Assert.Single(Model.Requests)[^1].Content);
        Assert.Single(await GetMessagesAsync(_branch));
        Assert.Equal("b", Assert.Single(await GetAsync<List<DailyUsage>>("/usage?utcOffset=0")).Model);
    }

    [Fact]
    public async Task SaysWhyItFailed()
    {
        await CreateProfileAsync("a");
        Model.Failure = "Out of credits.";

        Assert.EndsWith("""data: {"text":"","error":"Out of credits."}""", (await ImpersonateAsync(new { })).TrimEnd());
    }

    [Fact]
    public async Task NeedsAModelAndABranch()
    {
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"/branches/{_branch}/impersonation", new { });
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Post, "/branches/99/impersonation", new { });
    }

    private async Task<string> ImpersonateAsync(object input)
    {
        using var response = await SendAsync(HttpMethod.Post, $"/branches/{_branch}/impersonation", input);
        return await response.Content.ReadAsStringAsync();
    }
}
