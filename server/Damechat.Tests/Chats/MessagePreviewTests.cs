using Damechat.Core.Chats;

namespace Damechat.Tests.Chats;

public class MessagePreviewTests
{
    [Theory]
    [InlineData("**Rooftop**\n\n*She waves.*  \"Hi.\"", "Rooftop She waves. \"Hi.\"")]
    [InlineData(" \n", "")]
    public void FitsOnOneLine(string content, string expected) => Assert.Equal(expected, MessagePreview.From(content));
}
