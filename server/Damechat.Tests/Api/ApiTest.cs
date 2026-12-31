using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Damechat.Server.Completions;
using Damechat.Server.Data;
using Damechat.Server.Features.Characters;
using Damechat.Server.Features.Chats;
using Damechat.Server.Features.Connections;
using Damechat.Server.Features.Replies;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Damechat.Tests.Api;

/// <summary>Runs the real server on its own database, with only the model faked.</summary>
public abstract class ApiTest : IAsyncLifetime
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"damechat-{Guid.NewGuid():N}");
    private readonly TestServer _server;

    protected ApiTest()
    {
        _server = new TestServer(_folder, host => host.ConfigureTestServices(services => services.AddSingleton<ICompletionClient>(Model)));
        Http = _server.CreateClient();
    }

    protected FakeCompletionClient Model { get; } = new();
    protected HttpClient Http { get; }
    protected IServiceProvider Services => _server.Services;
    protected DamechatDatabase Database => Services.GetRequiredService<DamechatDatabase>();
    protected string[] AvatarFiles => Directory.GetFiles(Path.Combine(_folder, "avatars"));

    public virtual Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _server.DisposeAsync();
        Directory.Delete(_folder, recursive: true);
    }

    protected async Task<T> GetAsync<T>(string path) => (await Http.GetFromJsonAsync<T>($"/api{path}", Json))!;

    protected Task<T> PostAsync<T>(string path, object body) => SendAsync<T>(HttpMethod.Post, path, body);

    protected async Task<T> SendAsync<T>(HttpMethod method, string path, object body)
    {
        using var response = await SendAsync(method, path, body);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    protected Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
        => Http.SendAsync(new HttpRequestMessage(method, $"/api{path}") { Content = body is null ? null : JsonContent.Create(body, options: Json) });

    protected async Task AssertStatusAsync(HttpStatusCode expected, HttpMethod method, string path, object? body = null)
    {
        using var response = await SendAsync(method, path, body);
        Assert.True(expected == response.StatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    protected async Task<int> CreateProfileAsync(string model)
    {
        var connection = await PostAsync<ConnectionDto>("/connections", new { name = "Test", baseUrl = "http://localhost/v1", apiKey = "secret" });
        var profile = await PostAsync<ModelProfileDto>("/model-profiles", new { name = model, model, connectionId = connection.Id });
        return profile.Id;
    }

    /// <summary>A chat without a first message yet, which the API itself never leaves behind.</summary>
    protected async Task<ChatDto> CreateChatAsync(params string[] greetings)
    {
        var character = await PostAsync<CharacterDto>("/characters", new { name = "Mira", greetings, lorebookIds = Array.Empty<int>() });
        await using var scope = Services.CreateAsyncScope();
        Assert.True((await scope.ServiceProvider.GetRequiredService<ChatService>().CreateAsync(character.Id, 0, null, null)).IsSuccess(out var branch, out _));
        return await GetChatAsync(branch.ChatId);
    }

    protected Task<ChatDto> GetChatAsync(int id) => GetAsync<ChatDto>($"/chats/{id}");

    protected async Task<List<MessageDto>> GetMessagesAsync(int branchId)
        => (await GetAsync<BranchHistory>($"/branches/{branchId}/messages")).Messages;

    protected Task<int> BranchOffAsync(int chatId, int parentBranchId, int messageId)
        => PostAsync<int>($"/chats/{chatId}/branches", new { parentBranchId, messageId });

    /// <summary>Sends a message and waits for the replies.</summary>
    protected async Task<List<int>> SendMessageAsync(int branchId, string content, params int[] profileIds)
    {
        var started = await PostAsync<StartedReplies>($"/branches/{branchId}/messages", new { content, modelProfileIds = profileIds });
        await WaitForRepliesAsync(started);
        return started.MessageIds;
    }

    protected async Task WaitForRepliesAsync(StartedReplies replies)
    {
        using var stream = await OpenStreamAsync(replies);
        await stream.ReadToEndAsync();
    }

    protected async Task<StreamReader> OpenStreamAsync(StartedReplies replies)
        => new(await Http.GetStreamAsync($"/api/replies/stream?{string.Join('&', replies.MessageIds.Select(id => $"id={id}"))}"));
}
