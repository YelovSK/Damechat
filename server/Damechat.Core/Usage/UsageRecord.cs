namespace Damechat.Core.Usage;

/// <summary>What one request to a model used. Belongs to nothing, so that it outlives the chat it was made for.</summary>
public sealed class UsageRecord
{
    public int Id { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public required string Model { get; init; }
    public required int PromptTokens { get; init; }

    /// <summary>Part of the prompt tokens.</summary>
    public int? CachedTokens { get; init; }

    public required int CompletionTokens { get; init; }

    /// <summary>Part of the completion tokens.</summary>
    public int? ReasoningTokens { get; init; }

    /// <summary>In dollars. Null if the provider didn't say.</summary>
    public double? Cost { get; init; }
}
