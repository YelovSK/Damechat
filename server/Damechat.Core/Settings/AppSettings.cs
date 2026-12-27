namespace Damechat.Core.Settings;

/// <summary>A single row, created on first start.</summary>
public sealed class AppSettings
{
    public const int SingletonId = 1;

    public int Id { get; init; } = SingletonId;

    public string Instructions { get; set; } =
        """
        You are {{char}} in an ongoing roleplay with {{user}}. Write {{char}}'s next message.
        Stay in character, move the scene forward and show things through action and dialogue.
        Never write {{user}}'s words, thoughts or actions.
        """;

    /// <summary>Sent after the chat history, where models pay the most attention.</summary>
    public string PostHistoryInstructions { get; set; } = "";

    public string SummaryInstructions { get; set; } =
        """
        You keep the memory of a long roleplay between {{char}} and {{user}}.
        Merge the previous summary and the new messages into one updated summary, in past tense and third person.
        Keep events, decisions, promises, relationships, injuries, items and places that may matter later. Drop small talk and repetition.
        Reply with the summary only.
        """;

    /// <summary>How many of the latest messages are searched for lore keys.</summary>
    public int LoreScanMessages { get; set; } = 4;

    /// <summary>Once the messages not covered by a summary exceed this, the older half is summarized. Null turns summaries off.</summary>
    public int? SummaryThresholdTokens { get; set; } = 16_000;

    public int? DefaultModelProfileId { get; set; }

    /// <summary>Falls back to whichever profile wrote the latest reply.</summary>
    public int? SummaryModelProfileId { get; set; }

    public int? DefaultPersonaId { get; set; }
}
