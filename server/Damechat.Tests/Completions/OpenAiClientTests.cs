using System.IO.Pipelines;
using System.Net;
using System.Text.Json;
using Damechat.Core.Connections;
using Damechat.Core.Prompts;
using Damechat.Server.Completions;

namespace Damechat.Tests.Completions;

public class OpenAiClientTests
{
    private static readonly ModelProfile Profile = new()
    {
        Name = "Test",
        Model = "a/b",
        Temperature = 0.5,
        ExtraBody = """{ "min_p": 0.1, "temperature": 0.9 }""",
        Connection = new Connection { Name = "Test", BaseUrl = "https://example.com/api/v1/", ApiKey = "secret" },
    };

    [Fact]
    public async Task StreamsTextReasoningAndUsage()
    {
        var chunks = await StreamAsync(HttpStatusCode.OK,
            """
            : PROCESSING

            data: {"choices":[{"delta":{"role":"assistant","content":"","reasoning":"Hm"}}]}

            data: {"choices":[{"delta":{"content":"Hé"},"finish_reason":null}]}

            data: {"choices":[{"delta":{"content":"y"},"finish_reason":"stop"}]}

            data: {"provider":"DeepInfra","choices":[],"usage":{"prompt_tokens":7,"completion_tokens":2,"cost":0.001,"prompt_tokens_details":{"cached_tokens":5},"completion_tokens_details":{"reasoning_tokens":1}}}

            data: [DONE]

            """);

        Assert.Equal("Héy", string.Concat(chunks.Select(c => c.Content)));
        Assert.Equal("Hm", string.Concat(chunks.Select(c => c.Reasoning)));
        Assert.Contains(chunks, c => c.FinishReason == "stop");
        Assert.Equal(new CompletionUsage(7, 2, 0.001, CachedTokens: 5, ReasoningTokens: 1), chunks[^1].Usage);
        Assert.Equal("DeepInfra", chunks[^1].Provider);
    }

    [Theory]
    [InlineData("""{"prompt_tokens":7,"completion_tokens":2}""")]
    [InlineData("""{"prompt_tokens":7,"completion_tokens":2,"prompt_tokens_details":null,"completion_tokens_details":{}}""")]
    public async Task DetailsOfTheUsageAreOptional(string usage)
    {
        var chunks = await StreamAsync(HttpStatusCode.OK, $$"""data: {"choices":[],"usage":{{usage}}}""" + "\n\n");

        Assert.Equal(new CompletionUsage(7, 2), chunks[^1].Usage);
    }

    [Fact]
    public async Task SendsProfileSettingsWithExtraBodyOnTop()
    {
        var handler = new StubHandler(HttpStatusCode.OK, "data: [DONE]\n\n");

        await StreamAsync(handler);

        Assert.Equal("https://example.com/api/v1/chat/completions", handler.Url);
        Assert.Equal("Bearer secret", handler.Authorization);
        var body = JsonElement.Parse(handler.Body!);
        Assert.Equal("a/b", body.GetProperty("model").GetString());
        Assert.Equal("system", body.GetProperty("messages")[0].GetProperty("role").GetString());
        Assert.Equal(0.9, body.GetProperty("temperature").GetDouble());
        Assert.Equal(0.1, body.GetProperty("min_p").GetDouble());
        Assert.False(body.TryGetProperty("max_tokens", out _));
    }

    [Theory]
    [InlineData(HttpStatusCode.PaymentRequired, """{"error":{"message":"No credits","code":402}}""", "No credits")]
    [InlineData(HttpStatusCode.BadGateway, "<html>nginx</html>", "nginx")]
    [InlineData(HttpStatusCode.OK, "data: {\"error\":{\"message\":\"Overloaded\"}}\n\n", "Overloaded")]
    [InlineData(HttpStatusCode.OK, "data: {oops\n\n", "valid JSON")]
    public async Task ReportsProviderErrors(HttpStatusCode status, string body, string expected)
    {
        var exception = await Assert.ThrowsAsync<CompletionException>(() => StreamAsync(status, body));

        Assert.Contains(expected, exception.Message);
    }

    [Fact]
    public async Task GivesUpOnStalledStreams()
    {
        var pipe = new Pipe();
        await pipe.Writer.WriteAsync("data: {\"choices\":[{\"delta\":{\"content\":\"Hey\"}}]}\n\n"u8.ToArray());
        var handler = new StubHandler(HttpStatusCode.OK, new StreamContent(pipe.Reader.AsStream()));
        var client = new OpenAiClient(new HttpClient(handler) { Timeout = TimeSpan.FromMilliseconds(500) });

        await using var chunks = client.StreamAsync(Profile, [new PromptMessage(PromptRole.System, "Hi")], default).GetAsyncEnumerator();

        Assert.True(await chunks.MoveNextAsync());
        var exception = await Assert.ThrowsAsync<CompletionException>(async () => await chunks.MoveNextAsync());
        Assert.Contains("too long", exception.Message);
    }

    [Fact]
    public async Task ListsModels()
    {
        var handler = new StubHandler(HttpStatusCode.OK, """{"data":[{"id":"b"},{"id":"a","name":"A","context_length":1000}]}""");

        Assert.True((await new OpenAiClient(new HttpClient(handler)).ListModelsAsync(Profile.Connection!, default)).IsSuccess(out var models, out _));

        Assert.Equal([new ModelInfo("a", "A", 1000), new ModelInfo("b", null, null)], models);
    }

    private static Task<List<CompletionChunk>> StreamAsync(HttpStatusCode status, string body) => StreamAsync(new StubHandler(status, body));

    private static async Task<List<CompletionChunk>> StreamAsync(StubHandler handler)
    {
        var client = new OpenAiClient(new HttpClient(handler));
        var chunks = new List<CompletionChunk>();
        await foreach (var chunk in client.StreamAsync(Profile, [new PromptMessage(PromptRole.System, "Hi")], default))
            chunks.Add(chunk);

        return chunks;
    }

    private sealed class StubHandler(HttpStatusCode status, HttpContent response) : HttpMessageHandler
    {
        public StubHandler(HttpStatusCode status, string response) : this(status, new StringContent(response))
        {
        }

        public string? Url { get; private set; }
        public string? Authorization { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Url = request.RequestUri!.ToString();
            Authorization = request.Headers.Authorization?.ToString();
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status) { Content = response };
        }
    }
}
