namespace Damechat.Core.Presets;

/// <summary>A way of playing: what the model is told in every chat that uses it.</summary>
public sealed class Preset
{
    public int Id { get; init; }
    public required string Name { get; set; }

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
}
