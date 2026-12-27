using Damechat.Core.Presets;

namespace Damechat.Core.Settings;

/// <summary>A single row, created on first start.</summary>
public sealed class AppSettings
{
    public const int SingletonId = 1;

    public int Id { get; init; } = SingletonId;

    /// <summary>How many of the latest messages are searched for lore keys.</summary>
    public int LoreScanMessages { get; set; } = 4;

    /// <summary>Once the messages not covered by a summary exceed this, the older half is summarized. Null turns summaries off.</summary>
    public int? SummaryThresholdTokens { get; set; } = 16_000;

    /// <summary>For chats that haven't picked a preset.</summary>
    public int DefaultPresetId { get; set; }
    public Preset? DefaultPreset { get; init; }

    public int? DefaultModelProfileId { get; set; }

    /// <summary>Falls back to whichever profile wrote the latest reply.</summary>
    public int? SummaryModelProfileId { get; set; }

    public int? DefaultPersonaId { get; set; }
}
