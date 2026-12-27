using System.Text.Json;
using System.Text.Json.Serialization;

namespace Damechat.Server.Completions;

internal static class OpenAiJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };
}

internal sealed record StreamChunk(List<StreamChoice>? Choices, StreamUsage? Usage, StreamError? Error, string? Provider);

internal sealed record StreamChoice(StreamDelta? Delta, string? FinishReason);

/// <summary>Providers disagree on the field for reasoning: OpenRouter has "reasoning", DeepSeek "reasoning_content".</summary>
internal sealed record StreamDelta(string? Content, string? Reasoning, string? ReasoningContent);

internal sealed record StreamUsage(
    int PromptTokens,
    int CompletionTokens,
    double? Cost,
    PromptTokensDetails? PromptTokensDetails,
    CompletionTokensDetails? CompletionTokensDetails);

internal sealed record PromptTokensDetails(int? CachedTokens);

internal sealed record CompletionTokensDetails(int? ReasoningTokens);

internal sealed record StreamError(string? Message);

internal sealed record ModelList(List<ListedModel>? Data);

internal sealed record ListedModel(string Id, string? Name, int? ContextLength);
