using Damechat.Core.Lore;

namespace Damechat.Core.Prompts;

/// <summary>
/// Turns everything known about a chat into the messages sent to the model.
/// To add something to the prompt, add it to <see cref="SystemBlocks"/>.
/// </summary>
public static class PromptBuilder
{
    public static Prompt Build(PromptInput input) => Build(
        input,
        "Post-history instructions",
        Override(input.Character.PostHistoryInstructions, input.Preset.PostHistoryInstructions));

    /// <summary>
    /// Asks for the user's next message instead of the character's. Everything before the end stays the same,
    /// so that providers can reuse what they have cached.
    /// </summary>
    /// <param name="directions">What the user wants from the message. May be empty.</param>
    public static Prompt BuildImpersonation(PromptInput input, string directions)
    {
        var instructions = input.Preset.ImpersonationInstructions;
        if (!string.IsNullOrWhiteSpace(directions))
            instructions += $"\n\n# Directions for this message\n{directions}";

        return Build(input, "Impersonation instructions", instructions);
    }

    private static Prompt Build(PromptInput input, string closingName, string closingText)
    {
        var macros = new Macros(input.Character.Name, input.Persona?.Name);

        var system = SystemBlocks(input, macros).Where(block => block.Content.Length > 0).ToList();
        var closing = Block(closingName, macros.Expand(closingText));

        List<PromptBlock> blocks = closing.Content.Length > 0 ? [.. system, closing] : system;
        var blockTokens = blocks.Sum(block => block.Tokens);
        var (history, historyTokens) = FitNewest(input.History, input.TokenBudget - blockTokens);

        var messages = new List<PromptMessage>(history.Count + 2);
        if (system.Count > 0)
            messages.Add(new(PromptRole.System, string.Join("\n\n", system.Select(block => block.Content))));

        messages.AddRange(history);
        if (closing.Content.Length > 0)
            messages.Add(new(PromptRole.System, closing.Content));

        return new Prompt(blocks, messages, input.History.Count - history.Count, blockTokens + historyTokens);
    }

    // From what never changes to what changes often: providers cache the longest prefix that matches the last request.
    private static IEnumerable<PromptBlock> SystemBlocks(PromptInput input, Macros macros)
    {
        var character = input.Character;
        var recent = input.History.TakeLast(input.Settings.LoreScanMessages).Select(message => message.Content);
        var lore = LoreMatcher.Match(input.Lore, [.. recent]).Select(entry => entry.Content.Trim());

        yield return Block("Instructions", macros.Expand(Override(character.Instructions, input.Preset.Instructions)));
        yield return Section("Character", "{{char}}", character.Description);
        yield return Section("Personality", "{{char}}'s personality", character.Personality);
        yield return Section("Scenario", "Scenario", character.Scenario);
        yield return Section("Persona", "{{user}}", input.Persona?.Description);
        yield return Section("Example dialogue", "Examples of how {{char}} talks", character.ExampleDialogue);
        yield return Section("Summary", "The story so far", input.Summary);
        yield return Section("Lore", "World information", string.Join("\n\n", lore));

        PromptBlock Section(string name, string heading, string? text)
            => Block(name, string.IsNullOrWhiteSpace(text) ? "" : macros.Expand($"# {heading}\n{text.Trim()}"));
    }

    private static PromptBlock Block(string name, string content)
        => new(name, content.Trim(), TokenEstimator.Estimate(content.Trim()));

    private static string Override(string specific, string general)
        => string.IsNullOrWhiteSpace(specific)
            ? general
            : specific.Replace("{{original}}", general, StringComparison.OrdinalIgnoreCase);

    private static (List<PromptMessage> History, int Tokens) FitNewest(IReadOnlyList<PromptMessage> history, int budget)
    {
        var start = history.Count;
        var used = 0;
        while (start > 0)
        {
            var tokens = TokenEstimator.Estimate(history[start - 1]);
            var isNewest = start == history.Count;
            if (used + tokens > budget && !isNewest)
                break;

            used += tokens;
            start--;
        }

        return ([.. history.Skip(start)], used);
    }
}
