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
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public double? Cost { get; set; }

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
