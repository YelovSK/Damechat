using Damechat.Core.Chats;

namespace Damechat.Tests.Chats;

public class ChatTitleTests
{
    [Theory]
    [InlineData("  *waves* Hi there\nSecond line", "waves Hi there")]
    [InlineData("one two three four five six seven eight nine ten eleven twelve thirteen", "one two three four five six seven eight nine ten eleven…")]
    public void UsesTheStartOfTheFirstLine(string message, string expected)
        => Assert.Equal(expected, ChatTitle.FromMessage(message));
}
