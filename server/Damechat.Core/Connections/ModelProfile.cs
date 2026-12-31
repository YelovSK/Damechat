using System.ComponentModel.DataAnnotations.Schema;

namespace Damechat.Core.Connections;

/// <summary>A model together with the settings to call it with.</summary>
public sealed class ModelProfile
{
    public int Id { get; init; }
    public required string Name { get; set; }
    public int ConnectionId { get; set; }

    [NotMapped]
    public Connection? Connection { get; set; }

    public required string Model { get; set; }
    public int ContextTokens { get; set; } = 32_000;
    public int? MaxOutputTokens { get; set; }
    public double? Temperature { get; set; }
    public double? TopP { get; set; }

    /// <summary>JSON object merged into the request body, for anything provider-specific.</summary>
    public string? ExtraBody { get; set; }

    /// <summary>What is left of the context once the reply has its share.</summary>
    public int PromptTokenBudget => ContextTokens - (MaxOutputTokens ?? UnlimitedReplyReserve);

    private const int UnlimitedReplyReserve = 2_000;
}
