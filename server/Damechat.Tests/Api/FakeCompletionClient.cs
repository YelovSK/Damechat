using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Damechat.Core.Connections;
using Damechat.Core.Prompts;
using Damechat.Core.Results;
using Damechat.Server.Completions;

namespace Damechat.Tests.Api;

public sealed class FakeCompletionClient : ICompletionClient
{
    public ConcurrentQueue<IReadOnlyList<PromptMessage>> Requests { get; } = new();

    /// <summary>Replies pause after their first word until this completes.</summary>
    public Task Gate { get; set; } = Task.CompletedTask;

    public string? Failure { get; set; }

    public async IAsyncEnumerable<CompletionChunk> StreamAsync(
        ModelProfile profile,
        IReadOnlyList<PromptMessage> messages,
        [EnumeratorCancellation] CancellationToken ct)
    {
        Requests.Enqueue(messages);
        yield return new CompletionChunk("Hello", Reasoning: "Hmm.");
        await Gate.WaitAsync(ct);
        if (Failure is not null)
            throw new CompletionException(Failure);

        yield return new CompletionChunk($" from {profile.Model}", FinishReason: "stop", Usage: new CompletionUsage(10, 5, 0.01, CachedTokens: 8, ReasoningTokens: 2), Provider: "Host");
    }

    public Task<Result<List<ModelInfo>>> ListModelsAsync(Connection connection, CancellationToken ct)
        => Task.FromResult<Result<List<ModelInfo>>>(new List<ModelInfo> { new("a/b", "B", 1000) });
}
