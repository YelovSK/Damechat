using Damechat.Core.Lore;

namespace Damechat.Tests.Lore;

public class LoreMatcherTests
{
    [Theory]
    [InlineData("The ELF smiled.", "elf", true)]
    [InlineData("She did it herself.", "elf", false)]
    [InlineData("Shelf? No, an elf.", "elf", true)]
    [InlineData("彼は東京に行った", "東京", true)]
    [InlineData("Anything", " ", false)]
    public void MatchesWholeWords(string message, string key, bool expected)
    {
        var entry = new LoreEntry { Content = "", Keys = [key] };

        Assert.Equal(expected, LoreMatcher.Match([entry], [message]).Any());
    }

    [Fact]
    public void ConstantEntriesAlwaysMatchUnlessDisabled()
    {
        var on = new LoreEntry { Content = "", IsConstant = true };
        var off = new LoreEntry { Content = "", IsConstant = true, IsEnabled = false };

        Assert.Equal([on], LoreMatcher.Match([on, off], []));
    }
}
