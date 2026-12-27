using Damechat.Core.Characters;
using Damechat.Core.Lore;
using Damechat.Core.Personas;
using Damechat.Core.Presets;
using Damechat.Core.Settings;

namespace Damechat.Core.Prompts;

public sealed record PromptInput
{
    public required AppSettings Settings { get; init; }
    public required Preset Preset { get; init; }
    public required Character Character { get; init; }
    public Persona? Persona { get; init; }
    public IReadOnlyList<LoreEntry> Lore { get; init; } = [];

    /// <summary>What happened before <see cref="History"/>.</summary>
    public string? Summary { get; init; }

    public required IReadOnlyList<PromptMessage> History { get; init; }
    public required int TokenBudget { get; init; }
}
