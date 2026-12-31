using System.Net;
using Damechat.Server.Features.Login;

namespace Damechat.Tests.Api;

public sealed class LoginTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"damechat-{Guid.NewGuid():N}");

    [Fact]
    public async Task EverythingButTheLoginNeedsThePassword()
    {
        await using var server = Start("secret");
        using var http = server.CreateClient();
        Assert.True((await http.GetFromJsonAsync<LoginDto>("/api/login", ApiTest.Json))!.IsRequired);
        foreach (var path in new[] { "chats", "settings", "characters/1/avatar", "replies/stream?id=1", "nonsense" })
            Assert.Equal(HttpStatusCode.Unauthorized, await GetStatusAsync(http, path));

        Assert.Equal(HttpStatusCode.BadRequest, await LogInAsync(http, "Secret"));
        Assert.Equal(HttpStatusCode.Unauthorized, await GetStatusAsync(http, "chats"));

        Assert.Equal(HttpStatusCode.NoContent, await LogInAsync(http, "secret"));
        Assert.Equal(HttpStatusCode.OK, await GetStatusAsync(http, "chats"));

        await http.DeleteAsync("/api/login");
        Assert.Equal(HttpStatusCode.Unauthorized, await GetStatusAsync(http, "chats"));
    }

    [Fact]
    public async Task NothingIsAskedForWithoutAPassword()
    {
        await using var server = Start(null);
        using var http = server.CreateClient();

        Assert.False((await http.GetFromJsonAsync<LoginDto>("/api/login", ApiTest.Json))!.IsRequired);
        Assert.Equal(HttpStatusCode.OK, await GetStatusAsync(http, "chats"));
    }

    [Fact]
    public async Task GuessingIsLimited()
    {
        await using var server = Start("secret");
        using var http = server.CreateClient();
        for (var i = 0; i < 10; i++)
            Assert.Equal(HttpStatusCode.BadRequest, await LogInAsync(http, $"guess {i}"));

        Assert.Equal(HttpStatusCode.TooManyRequests, await LogInAsync(http, "secret"));
    }

    [Fact]
    public async Task LoginsSurviveARestartButNotANewPassword()
    {
        string cookie;
        await using (var server = Start("secret"))
        {
            using var response = await server.CreateClient().PostAsJsonAsync("/api/login", new LoginInput("secret"), ApiTest.Json);
            cookie = response.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        }

        Assert.Equal(HttpStatusCode.OK, await GetChatsWithCookieAsync("secret"));
        Assert.Equal(HttpStatusCode.Unauthorized, await GetChatsWithCookieAsync("changed"));

        async Task<HttpStatusCode> GetChatsWithCookieAsync(string password)
        {
            await using var server = Start(password);
            using var http = server.CreateClient();
            http.DefaultRequestHeaders.Add("Cookie", cookie);
            return await GetStatusAsync(http, "chats");
        }
    }

    [Fact]
    public void AnEmptyPasswordIsAMistake() => Assert.Throws<InvalidOperationException>(() => Start("").CreateClient());

    [Theory]
    [InlineData("secret\n")]
    [InlineData("secret\r\n")]
    public async Task ThePasswordEndsBeforeALineBreak(string password)
    {
        await using var server = Start(password);

        Assert.Equal(HttpStatusCode.NoContent, await LogInAsync(server.CreateClient(), "secret"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private TestServer Start(string? password) => new(_folder, host =>
    {
        if (password is not null)
            host.UseSetting("Password", password);
    });

    private static async Task<HttpStatusCode> GetStatusAsync(HttpClient http, string path)
    {
        using var response = await http.GetAsync($"/api/{path}");
        return response.StatusCode;
    }

    private static async Task<HttpStatusCode> LogInAsync(HttpClient http, string password)
    {
        using var response = await http.PostAsJsonAsync("/api/login", new LoginInput(password), ApiTest.Json);
        return response.StatusCode;
    }
}
