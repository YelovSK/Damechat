using Damechat.Core.Connections;

namespace Damechat.Core.Chats;

/// <summary>How a reply was made. Copied from the profile, which may change or be deleted later.</summary>
public sealed class GenerationInfo
{
    public required string ProfileName { get; init; }
    public required string Model { get; init; }
    public int? MaxOutputTokens { get; init; }
    public double? Temperature { get; init; }
    public double? TopP { get; init; }
    public string? ExtraBody { get; init; }

    public string? Reasoning { get; set; }
    public string? Error { get; set; }
    public string? FinishReason { get; set; }

    /// <summary>The host that a router like OpenRouter picked. Null when talking to a model directly.</summary>
    public string? Provider { get; set; }

    public int? PromptTokens { get; set; }

    /// <summary>The part of the prompt tokens that the provider had cached.</summary>
    public int? CachedTokens { get; set; }

    public int? CompletionTokens { get; set; }

    /// <summary>The part of the completion tokens spent on reasoning.</summary>
    public int? ReasoningTokens { get; set; }

    public double? Cost { get; set; }

    /// <summary>From sending the request to the first text or visible reasoning. Null if none arrived.</summary>
    public int? FirstTokenMs { get; set; }

    /// <summary>From sending the request to its end, whether the reply was completed, stopped or failed.</summary>
    public int? TotalMs { get; set; }

    public static GenerationInfo From(ModelProfile profile) => new()
    {
        ProfileName = profile.Name,
        Model = profile.Model,
        MaxOutputTokens = profile.MaxOutputTokens,
        Temperature = profile.Temperature,
        TopP = profile.TopP,
        ExtraBody = profile.ExtraBody,
    };
}
