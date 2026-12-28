using System.Net.Http.Headers;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Damechat.Core.Connections;
using Damechat.Core.Prompts;
using Damechat.Core.Results;

namespace Damechat.Server.Completions;

public sealed class OpenAiClient(HttpClient http) : ICompletionClient
{
    public async IAsyncEnumerable<CompletionChunk> StreamAsync(
        ModelProfile profile,
        IReadOnlyList<PromptMessage> messages,
        [EnumeratorCancellation] CancellationToken ct)
    {
        using var request = Request(HttpMethod.Post, profile.Connection!, "chat/completions");
        request.Content = new StringContent(RequestBody(profile, messages), Encoding.UTF8, "application/json");

        using var response = await SendAsync(request, ct);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);

        // The client's own timeout ends with the headers.
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(ct);
        await using var events = SseParser.Create(stream, (_, data) => ParseChunk(data)).EnumerateAsync(stall.Token).GetAsyncEnumerator(stall.Token);

        while (await TranslateErrorsAsync(MoveNextAsync, ct))
        {
            if (events.Current.Data is { } chunk)
                yield return chunk;
        }

        async Task<bool> MoveNextAsync()
        {
            stall.CancelAfter(http.Timeout);
            return await events.MoveNextAsync();
        }
    }

    public async Task<Result<List<ModelInfo>>> ListModelsAsync(Connection connection, CancellationToken ct)
    {
        try
        {
            using var request = Request(HttpMethod.Get, connection, "models");
            using var response = await SendAsync(request, ct);
            var body = await TranslateErrorsAsync(() => response.Content.ReadFromJsonAsync<ModelList>(OpenAiJson.Options, ct), ct);
            return (body?.Data ?? [])
                .Select(model => new ModelInfo(model.Id, model.Name, model.ContextLength))
                .OrderBy(model => model.Id, StringComparer.Ordinal)
                .ToList();
        }
        catch (CompletionException exception)
        {
            return Error.Upstream(exception.Message);
        }
    }

    private static HttpRequestMessage Request(HttpMethod method, Connection connection, string path)
    {
        var request = new HttpRequestMessage(method, $"{connection.BaseUrl.TrimEnd('/')}/{path}");
        if (connection.ApiKey.Length > 0)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", connection.ApiKey);

        return request;
    }

    private static string RequestBody(ModelProfile profile, IReadOnlyList<PromptMessage> messages)
    {
        var body = new JsonObject
        {
            ["model"] = profile.Model,
            ["messages"] = new JsonArray(
            [
                .. messages.Select(message => new JsonObject
                {
                    ["role"] = message.Role switch
                    {
                        PromptRole.System => "system",
                        PromptRole.User => "user",
                        PromptRole.Assistant => "assistant",
                        _ => throw new ArgumentOutOfRangeException(nameof(messages), message.Role, null),
                    },
                    ["content"] = message.Content,
                }),
            ]),
            ["stream"] = true,
            ["stream_options"] = new JsonObject { ["include_usage"] = true },
        };

        if (profile.MaxOutputTokens is { } maxTokens)
            body["max_tokens"] = maxTokens;
        if (profile.Temperature is { } temperature)
            body["temperature"] = temperature;
        if (profile.TopP is { } topP)
            body["top_p"] = topP;

        if (profile.ExtraBody is { } extra)
        {
            foreach (var (name, value) in JsonNode.Parse(extra)!.AsObject())
                body[name] = value?.DeepClone();
        }

        return body.ToJsonString();
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var response = await TranslateErrorsAsync(() => http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct), ct);
        if (response.IsSuccessStatusCode)
            return response;

        using (response)
        {
            var body = await TranslateErrorsAsync(() => response.Content.ReadAsStringAsync(ct), ct);
            throw new CompletionException($"The provider answered {(int)response.StatusCode}: {ErrorMessage(body)}");
        }
    }

    private static CompletionChunk? ParseChunk(ReadOnlySpan<byte> data)
    {
        if (data.SequenceEqual("[DONE]"u8))
            return null;

        var chunk = JsonSerializer.Deserialize<StreamChunk>(data, OpenAiJson.Options);
        if (chunk?.Error is { } error)
            throw new CompletionException(error.Message ?? "The provider reported an error without saying which.");

        var choice = chunk?.Choices is [var first, ..] ? first : null;
        return new CompletionChunk(
            choice?.Delta?.Content ?? "",
            choice?.Delta?.Reasoning ?? choice?.Delta?.ReasoningContent ?? "",
            choice?.FinishReason,
            chunk?.Usage is { } usage
                ? new CompletionUsage(
                    usage.PromptTokens,
                    usage.CompletionTokens,
                    usage.Cost,
                    usage.PromptTokensDetails?.CachedTokens,
                    usage.CompletionTokensDetails?.ReasoningTokens)
                : null,
            chunk?.Provider);
    }

    private static string ErrorMessage(string body)
    {
        const int maxLength = 500;
        try
        {
            if (JsonSerializer.Deserialize<StreamChunk>(body, OpenAiJson.Options)?.Error?.Message is { } message)
                return message;
        }
        catch (JsonException)
        {
            // Proxies and local servers tend to answer with plain text or HTML.
        }

        return body.Length > maxLength ? body[..maxLength] : body;
    }

    private static async Task<T> TranslateErrorsAsync<T>(Func<Task<T>> action, CancellationToken ct)
    {
        try
        {
            return await action();
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            throw new CompletionException($"Couldn't reach the provider: {exception.Message}", exception);
        }
        catch (JsonException exception)
        {
            throw new CompletionException("The provider sent something that isn't valid JSON.", exception);
        }
        catch (OperationCanceledException exception) when (!ct.IsCancellationRequested)
        {
            throw new CompletionException("The provider took too long to answer.", exception);
        }
    }
}
