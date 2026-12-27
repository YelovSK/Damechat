namespace Damechat.Core.Prompts;

public enum PromptRole
{
    System,
    User,
    Assistant,
}

public sealed record PromptMessage(PromptRole Role, string Content);

/// <summary>A named part of the prompt around the chat history, so the user can see where the text comes from.</summary>
public sealed record PromptBlock(string Name, string Content, int Tokens);

/// <param name="Messages">Exactly what is sent to the model.</param>
/// <param name="DroppedMessages">How many of the oldest messages didn't fit.</param>
/// <param name="Tokens">An estimate, since every model counts differently.</param>
public sealed record Prompt(
    IReadOnlyList<PromptBlock> Blocks,
    IReadOnlyList<PromptMessage> Messages,
    int DroppedMessages,
    int Tokens);
