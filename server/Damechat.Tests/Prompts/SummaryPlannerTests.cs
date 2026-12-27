using Damechat.Core.Prompts;

namespace Damechat.Tests.Prompts;

public class SummaryPlannerTests
{
    private static readonly List<PromptMessage> TenMessages =
        [.. Enumerable.Repeat(new PromptMessage(PromptRole.User, new string('x', 384)), 10)];

    [Theory]
    [InlineData(1000, 0)]
    [InlineData(999, 6)]
    [InlineData(1, 9)]
    public void SummarizesTheOlderHalfOnceOverTheThreshold(int threshold, int expected)
        => Assert.Equal(expected, SummaryPlanner.CountToSummarize(TenMessages, threshold));

    [Fact]
    public void BuildsOnThePreviousSummary()
    {
        var prompt = SummaryPlanner.BuildPrompt("Remember {{char}}.", "Mira", "Tom", "They met.", [new(PromptRole.User, "Hi.")]);

        Assert.Equal("Remember Mira.", prompt[0].Content);
        Assert.Equal("# Previous summary\nThey met.\n\n# New messages\n\nTom: Hi.", prompt[1].Content);
    }
}
