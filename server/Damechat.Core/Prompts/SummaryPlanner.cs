using System.Text;

namespace Damechat.Core.Prompts;

/// <summary>Decides when old messages move into the summary, and how the model is asked to do it.</summary>
public static class SummaryPlanner
{
    // The latest reply and the message it answers, so that there is something to answer when it is rerolled.
    private const int AlwaysKept = 2;

    /// <summary>
    /// How many of the oldest messages to summarize. Zero until the history outgrows the threshold, then enough to
    /// halve it, so that summaries stay rare and the prompt prefix stays cacheable in between.
    /// </summary>
    public static int CountToSummarize(IReadOnlyList<PromptMessage> history, int thresholdTokens)
    {
        var remaining = history.Sum(TokenEstimator.Estimate);
        if (remaining <= thresholdTokens)
            return 0;

        var count = 0;
        while (count < history.Count - AlwaysKept && remaining > thresholdTokens / 2)
            remaining -= TokenEstimator.Estimate(history[count++]);

        return count;
    }

    public static IReadOnlyList<PromptMessage> BuildPrompt(
        string instructions,
        string characterName,
        string? userName,
        string? previousSummary,
        IEnumerable<PromptMessage> messages)
    {
        var macros = new Macros(characterName, userName);
        var text = new StringBuilder();
        if (previousSummary is not null)
            text.Append("# Previous summary\n").Append(previousSummary).Append("\n\n");

        text.Append("# New messages");
        foreach (var message in messages)
        {
            var speaker = macros.Expand(message.Role == PromptRole.User ? "{{user}}" : "{{char}}");
            text.Append("\n\n").Append(speaker).Append(": ").Append(message.Content);
        }

        return
        [
            new(PromptRole.System, macros.Expand(instructions)),
            new(PromptRole.User, text.ToString()),
        ];
    }
}
