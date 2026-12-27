using System.Runtime.CompilerServices;
using Damechat.Core.Connections;
using Damechat.Core.Prompts;
using Damechat.Core.Usage;
using Damechat.Server.Data;

namespace Damechat.Server.Completions;

/// <summary>The way to ask a model for anything, because it keeps track of what that costs.</summary>
public sealed class MeteredCompletions(ICompletionClient client, IServiceScopeFactory scopes)
{
    /// <inheritdoc cref="ICompletionClient.StreamAsync"/>
    public async IAsyncEnumerable<CompletionChunk> StreamAsync(
        ModelProfile profile,
        IReadOnlyList<PromptMessage> messages,
        [EnumeratorCancellation] CancellationToken ct)
    {
        CompletionUsage? usage = null;
        try
        {
            await foreach (var chunk in client.StreamAsync(profile, messages, ct))
            {
                usage = chunk.Usage ?? usage;
                yield return chunk;
            }
        }
        finally
        {
            if (usage is not null)
                await RecordAsync(profile.Model, usage);
        }
    }

    private async Task RecordAsync(string model, CompletionUsage usage)
    {
        // Its own context, because the caller's may hold changes that aren't ready to be saved.
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DamechatDbContext>();
        db.UsageRecords.Add(new UsageRecord
        {
            Model = model,
            PromptTokens = usage.PromptTokens,
            CachedTokens = usage.CachedTokens,
            CompletionTokens = usage.CompletionTokens,
            ReasoningTokens = usage.ReasoningTokens,
            Cost = usage.Cost,
        });
        await db.SaveChangesAsync();
    }
}
