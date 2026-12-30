using System.Net;
using Damechat.Core.Chats;
using Damechat.Core.Prompts;
using Damechat.Server.Features.Chats;
using Damechat.Server.Features.Connections;
using Damechat.Server.Features.Personas;
using Damechat.Server.Features.Presets;
using Damechat.Server.Features.Replies;
using Damechat.Server.Features.Settings;

namespace Damechat.Tests.Api;

public class ReplyTests : ApiTest
{
    private int _chat;
    private int _branch;

    public override async Task InitializeAsync()
    {
        var chat = await CreateChatAsync("Hi.");
        _chat = chat.Id;
        _branch = chat.Branches[0].Id;
    }

    [Fact]
    public async Task SeveralModelsReplyAsAlternates()
    {
        int[] profiles = [await CreateProfileAsync("a"), await CreateProfileAsync("b")];

        var replies = await SendMessageAsync(_branch, "One", profiles);

        var reply = (await GetMessagesAsync(_branch))[^1];
        Assert.Equal(replies, reply.Alternates);
        Assert.Equal(("Hello from a", MessageStatus.Complete), (reply.Content, reply.Status));
        Assert.Equal(("a", true, "stop", 5, 0.01),
            (reply.Generation!.Model, reply.Generation.HasReasoning, reply.Generation.FinishReason, reply.Generation.CompletionTokens, reply.Generation.Cost));
        Assert.Equal(("Host", 8, 2), (reply.Generation.Provider, reply.Generation.CachedTokens, reply.Generation.ReasoningTokens));
        Assert.Equal("Hmm.", await GetAsync<string>($"/messages/{reply.Id}/reasoning"));

        var other = (await GetAsync<List<MessageDto>>($"/messages/{reply.Id}/alternates"))[1];
        Assert.Equal((replies[1], "Hello from b"), (other.Id, other.Content));
        Assert.Equal(replies, other.Alternates);

        await SendAsync(HttpMethod.Put, $"/branches/{_branch}/head", new { messageId = replies[1] });
        Assert.Equal("Hello from b", (await GetMessagesAsync(_branch))[^1].Content);
    }

    [Fact]
    public async Task RerollingAddsAnAlternateAnsweringTheSameMessage()
    {
        var profile = await CreateProfileAsync("a");
        var first = await SendMessageAsync(_branch, "One", profile);

        var second = await PostAsync<StartedReplies>($"/branches/{_branch}/replies", new { modelProfileIds = new[] { profile } });
        await WaitForRepliesAsync(second);

        var messages = await GetMessagesAsync(_branch);
        Assert.Equal(3, messages.Count);
        Assert.Equal([.. first, .. second.MessageIds], messages[^1].Alternates);
        Assert.Equal(second.MessageIds[0], messages[^1].Id);
        Assert.All(Model.Requests, request => Assert.Equal("One", request[^1].Content));
        var listed = Assert.Single(Assert.Single(await GetAsync<List<ChatListItem>>("/chats")).Branches);
        Assert.Equal((3, messages[^1].Content), (listed.MessageCount, listed.Preview));
    }

    [Fact]
    public async Task StreamCatchesUpLateReadersAndEndsOnceSaved()
    {
        var gate = new TaskCompletionSource();
        Model.Gate = gate.Task;
        var started = await StartAsync();

        await UntilAsync(() => Task.FromResult(!Model.Requests.IsEmpty));
        using var stream = await OpenStreamAsync(started);
        string? line;
        do
            line = await stream.ReadLineAsync();
        while (line is not null && !line.Contains("Hello"));
        Assert.NotNull(line);

        gate.SetResult();
        var events = await stream.ReadToEndAsync();

        Assert.Contains(" from a", events);
        Assert.EndsWith($$"""event: end{{"\n"}}data: {"messageId":{{started.MessageIds[0]}},"content":"","reasoning":""}""", events.TrimEnd());
        Assert.Equal(MessageStatus.Complete, (await GetMessagesAsync(_branch))[^1].Status);
    }

    [Fact]
    public async Task StoppingKeepsWhatWasWritten()
    {
        Model.Gate = new TaskCompletionSource().Task;
        var started = await StartAsync();
        await UntilAsync(() => Task.FromResult(!Model.Requests.IsEmpty));

        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"/branches/{_branch}/messages", new { content = "Two", modelProfileIds = Array.Empty<int>() });
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"/branches/{_branch}/replies", new { modelProfileIds = Array.Empty<int>() });
        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Post, $"/replies/{started.MessageIds[0]}/stop");

        Assert.Equal(MessageStatus.Stopped, (await GetMessagesAsync(_branch))[^1].Status);
    }

    [Fact]
    public async Task TimesTheFirstTokenAndTheWholeReply()
    {
        var gate = new TaskCompletionSource();
        Model.Gate = gate.Task;
        var started = await StartAsync();
        await UntilAsync(() => Task.FromResult(!Model.Requests.IsEmpty));

        await Task.Delay(100);
        gate.SetResult();
        await WaitForRepliesAsync(started);

        var generation = (await GetMessagesAsync(_branch))[^1].Generation!;
        Assert.True(generation.FirstTokenMs < generation.TotalMs, $"{generation.FirstTokenMs} < {generation.TotalMs}");
    }

    [Fact]
    public async Task DeletingACharacterTakesItsChatsAlongEvenWhileOneIsBeingAnswered()
    {
        var other = await CreateChatAsync("Hello.");
        var character = (await GetChatAsync(_chat)).Character.Id;
        Model.Gate = new TaskCompletionSource().Task;
        await StartAsync();

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/characters/{character}");

        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Get, $"/characters/{character}");
        Assert.Equal(other.Id, Assert.Single(await GetAsync<List<ChatListItem>>("/chats")).Id);
    }

    [Fact]
    public async Task ReplyBeingWrittenCanBeDeleted()
    {
        Model.Gate = new TaskCompletionSource().Task;
        var started = await StartAsync();

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/branches/{_branch}/messages/{started.MessageIds[0]}");

        Assert.Equal("One", (await GetMessagesAsync(_branch))[^1].Content);
    }

    [Fact]
    public async Task FailureIsKeptWithItsReason()
    {
        Model.Failure = "Out of credits.";

        await SendMessageAsync(_branch, "One", await CreateProfileAsync("a"));

        var reply = (await GetMessagesAsync(_branch))[^1];
        Assert.Equal((MessageStatus.Failed, "Out of credits.", "Hello"), (reply.Status, reply.Generation!.Error, reply.Content));
        Assert.NotNull(reply.Generation.TotalMs);
    }

    [Fact]
    public async Task NeedsAModelAndAMessage()
    {
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"/branches/{_branch}/messages", new { content = "One", modelProfileIds = Array.Empty<int>() });
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"/branches/{_branch}/replies", new { modelProfileIds = new[] { await CreateProfileAsync("a") } });
    }

    [Fact]
    public async Task LongHistoryIsSummarizedAndTheSummaryReplacesIt()
    {
        await CreateProfileAsync("a");
        var settings = await GetAsync<SettingsDto>("/settings");
        await SendAsync<SettingsDto>(HttpMethod.Put, "/settings", settings with { SummaryThresholdTokens = 1_000 });
        var longText = new string('x', 6_000);
        await SendMessageAsync(_branch, longText);
        await SendMessageAsync(_branch, "Two");
        await UntilAsync(async () => (await GetPromptAsync()).Messages.All(message => message.Content != longText));

        var prompt = await GetPromptAsync();
        Assert.Contains(prompt.Blocks, block => block is { Name: "Summary", Content: "# The story so far\nHello from a" });
        Assert.Contains(prompt.Messages, message => message.Content == "Two");
        Assert.Contains(await GetMessagesAsync(_branch), message => message.Content == longText);

        foreach (var summary in (await GetHistoryAsync()).Summaries)
            await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/summaries/{summary.Id}");

        Assert.Contains((await GetPromptAsync()).Messages, message => message.Content == longText);
    }

    [Fact]
    public async Task ChatsUseTheirPresetOrTheDefault()
    {
        await CreateProfileAsync("a");
        var byDefault = (await GetPromptAsync()).Blocks[0].Content;
        var preset = await PostAsync<PresetDto>("/presets", new { name = "Pirate", instructions = "Talk like a pirate." });

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Put, $"/chats/{_chat}/preset", new { presetId = preset.Id });
        Assert.Equal("Talk like a pirate.", (await GetPromptAsync()).Blocks[0].Content);

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/presets/{preset.Id}");
        Assert.Equal(byDefault, (await GetPromptAsync()).Blocks[0].Content);

    }

    [Fact]
    public async Task FirstModelIsTheDefaultAndRepliesWhenNoneIsPicked()
    {
        var first = await CreateProfileAsync("a");
        await CreateProfileAsync("b");
        Assert.Equal([true, false], (await GetAsync<List<ModelProfileDto>>("/model-profiles")).Select(profile => profile.IsDefault));

        await SendMessageAsync(_branch, "One");
        Assert.Equal("Hello from a", (await GetMessagesAsync(_branch))[^1].Content);

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/model-profiles/{first}");
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"/branches/{_branch}/messages", new { content = "Two", modelProfileIds = Array.Empty<int>() });
    }

    [Fact]
    public async Task ThereDoesntHaveToBeADefaultPersona()
    {
        var persona = await PostAsync<PersonaDto>("/personas", new { name = "Tom" });
        await MakeDefaultAsync("personas", persona.Id);
        Assert.True(Assert.Single(await GetAsync<List<PersonaDto>>("/personas")).IsDefault);

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/personas/{persona.Id}/default");
        Assert.False(Assert.Single(await GetAsync<List<PersonaDto>>("/personas")).IsDefault);
    }

    [Fact]
    public async Task OnlyPresetsThatArentTheDefaultCanBeDeleted()
    {
        var first = Assert.Single(await GetAsync<List<PresetDto>>("/presets"));
        var second = await PostAsync<PresetDto>("/presets", new { name = "Pirate" });
        Assert.Equal((true, false), (first.IsDefault, second.IsDefault));
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Delete, $"/presets/{first.Id}");

        await MakeDefaultAsync("presets", second.Id);

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/presets/{first.Id}");
        Assert.True(Assert.Single(await GetAsync<List<PresetDto>>("/presets")).IsDefault);
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Put, $"/presets/{first.Id}/default");
    }

    private Task MakeDefaultAsync(string collection, int id)
        => AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Put, $"/{collection}/{id}/default");

    private Task<Prompt> GetPromptAsync() => GetAsync<Prompt>($"/branches/{_branch}/prompt");

    private Task<BranchHistory> GetHistoryAsync() => GetAsync<BranchHistory>($"/branches/{_branch}/messages");

    private async Task<StartedReplies> StartAsync()
        => await PostAsync<StartedReplies>($"/branches/{_branch}/messages", new { content = "One", modelProfileIds = new[] { await CreateProfileAsync("a") } });

    private static async Task UntilAsync(Func<Task<bool>> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!await condition())
            await Task.Delay(10, timeout.Token);
    }
}
