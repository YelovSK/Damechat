using System.Runtime.CompilerServices;
using Damechat.Core.Connections;
using Damechat.Core.Prompts;
using Damechat.Core.Usage;
using Damechat.Server.Data;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Completions;

/// <summary>The way to ask a model for anything, because it keeps track of what that costs.</summary>
public sealed class MeteredCompletions(ICompletionClient client, DamechatDatabase db)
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

    private Task RecordAsync(string model, CompletionUsage usage) => db.UsageRecords.AddAsync(new UsageRecord
    {
        Model = model,
        PromptTokens = usage.PromptTokens,
        CachedTokens = usage.CachedTokens,
        CompletionTokens = usage.CompletionTokens,
        ReasoningTokens = usage.ReasoningTokens,
        Cost = usage.Cost,
    });
}
