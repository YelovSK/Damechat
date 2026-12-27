using System.Globalization;

namespace Damechat.Core.Lore;

public static class LoreMatcher
{
    /// <summary>The entries that belong in the prompt, given the latest messages.</summary>
    public static IEnumerable<LoreEntry> Match(IEnumerable<LoreEntry> entries, IReadOnlyList<string> recentMessages)
        => entries
            .Where(entry => entry.IsEnabled)
            .Where(entry => entry.IsConstant || entry.Keys.Any(key => recentMessages.Any(text => Mentions(text, key))))
            .OrderBy(entry => entry.SortOrder);

    private static bool Mentions(ReadOnlySpan<char> text, string key)
    {
        var word = key.AsSpan().Trim();
        if (word.IsEmpty)
            return false;

        for (var start = 0; ;)
        {
            var offset = text[start..].IndexOf(word, StringComparison.OrdinalIgnoreCase);
            if (offset < 0)
                return false;

            start += offset;
            var end = start + word.Length;
            var startsInsideWord = start > 0 && IsWordPart(text[start - 1]) && IsWordPart(text[start]);
            var endsInsideWord = end < text.Length && IsWordPart(text[end - 1]) && IsWordPart(text[end]);
            if (!startsInsideWord && !endsInsideWord)
                return true;

            start++;
        }
    }

    // OtherLetter covers scripts such as Japanese and Chinese, which don't put spaces between words.
    private static bool IsWordPart(char c)
        => char.IsLetterOrDigit(c) && char.GetUnicodeCategory(c) != UnicodeCategory.OtherLetter;
}
