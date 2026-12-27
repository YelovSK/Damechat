using System.Text;

namespace Damechat.Core.Prompts;

/// <summary>
/// Guesses token counts, because an OpenAI-compatible API can have any tokenizer behind it.
/// Counts bytes rather than characters, since non-Latin text takes more tokens per character.
/// </summary>
public static class TokenEstimator
{
    private const int BytesPerToken = 4;
    private const int TokensPerMessage = 4;

    public static int Estimate(string text) => (Encoding.UTF8.GetByteCount(text) + BytesPerToken - 1) / BytesPerToken;

    public static int Estimate(PromptMessage message) => Estimate(message.Content) + TokensPerMessage;
}
