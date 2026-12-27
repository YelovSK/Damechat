using System.Net;
using Damechat.Core.Chats;
using Damechat.Core.Prompts;
using Damechat.Server.Features.Chats;
using Damechat.Server.Features.Replies;
using Damechat.Server.Features.Settings;

namespace Damechat.Tests.Api;

public class ReplyTests : ApiTest
{
    private int _branch;

    public override async Task InitializeAsync() => _branch = (await CreateChatAsync("Hi.")).Branches[0].Id;

    [Fact]
    public async Task SeveralModelsReplyAsAlternates()
    {
        int[] profiles = [await CreateProfileAsync("a"), await CreateProfileAsync("b")];

        var replies = await SendMessageAsync(_branch, "One", profiles);

        var reply = (await GetMessagesAsync(_branch))[^1];
        Assert.Equal(replies, reply.Alternates);
        Assert.Equal(("Hello from a", MessageStatus.Complete), (reply.Content, reply.Status));
        Assert.Equal(("a", "Hmm.", "stop", 5, 0.01),
            (reply.Generation!.Model, reply.Generation.Reasoning, reply.Generation.FinishReason, reply.Generation.CompletionTokens, reply.Generation.Cost));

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
    }

    [Fact]
    public async Task StreamCatchesUpLateReadersAndEndsOnceSaved()
    {
        var gate = new TaskCompletionSource();
        Model.Gate = gate.Task;
        var started = await StartAsync();

        await UntilAsync(() => Task.FromResult(!Model.Requests.IsEmpty));
        var stream = WaitForRepliesAsync(started);
        gate.SetResult();
        var events = await stream;

        Assert.Contains("Hello", events);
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
        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Post, $"/replies/{started.MessageIds[0]}/stop");

        Assert.Equal(MessageStatus.Stopped, (await GetMessagesAsync(_branch))[^1].Status);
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
        var profile = await CreateProfileAsync("a");
        var settings = await GetAsync<SettingsDto>("/settings");
        await SendAsync<SettingsDto>(HttpMethod.Put, "/settings", settings with { SummaryThresholdTokens = null, DefaultModelProfileId = profile });
        var longText = new string('x', 6_000);
        await SendMessageAsync(_branch, longText);

        await SendAsync<SettingsDto>(HttpMethod.Put, "/settings", settings with { SummaryThresholdTokens = 1_000, DefaultModelProfileId = profile });
        await SendMessageAsync(_branch, "Two");
        await UntilAsync(async () => (await GetHistoryAsync()).Summaries.Count > 0);

        var prompt = await GetAsync<Prompt>($"/branches/{_branch}/prompt");
        Assert.Contains(prompt.Blocks, block => block is { Name: "Summary", Content: "# The story so far\nHello from a" });
        Assert.DoesNotContain(prompt.Messages, message => message.Content == longText);
        Assert.Contains(prompt.Messages, message => message.Content == "Two");
        Assert.Contains(await GetMessagesAsync(_branch), message => message.Content == longText);

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/summaries/{(await GetHistoryAsync()).Summaries[0].Id}");
        prompt = await GetAsync<Prompt>($"/branches/{_branch}/prompt");
        Assert.Contains(prompt.Messages, message => message.Content == longText);
    }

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
