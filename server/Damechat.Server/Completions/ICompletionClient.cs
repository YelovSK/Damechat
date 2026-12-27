using Damechat.Core.Connections;
using Damechat.Core.Prompts;
using Damechat.Core.Results;

namespace Damechat.Server.Completions;

public interface ICompletionClient
{
    /// <summary>Streams a reply. <paramref name="profile"/> must have its connection loaded.</summary>
    /// <exception cref="CompletionException">The provider refused the request or the stream broke off.</exception>
    IAsyncEnumerable<CompletionChunk> StreamAsync(ModelProfile profile, IReadOnlyList<PromptMessage> messages, CancellationToken ct);

    Task<Result<List<ModelInfo>>> ListModelsAsync(Connection connection, CancellationToken ct);
}

public sealed record CompletionChunk(
    string Content = "",
    string Reasoning = "",
    string? FinishReason = null,
    CompletionUsage? Usage = null,
    string? Provider = null);

public sealed record CompletionUsage(
    int PromptTokens,
    int CompletionTokens,
    double? Cost = null,
    int? CachedTokens = null,
    int? ReasoningTokens = null);

public sealed record ModelInfo(string Id, string? Name, int? ContextLength);

/// <summary>Carries a message meant for the user.</summary>
public sealed class CompletionException(string message, Exception? inner = null) : Exception(message, inner);
