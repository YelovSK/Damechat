using Damechat.Core.Chats;

namespace Damechat.Tests.Chats;

public class MessageTreeTests
{
    // 1a ─ 2u ─┬ 3a ─ 5u ─ 6a
    //          └ 4a ─ 7u ─ 8a
    private static readonly MessageTree Tree = new(
    [
        new(1, null, MessageRole.Assistant, 1),
        new(2, 1, MessageRole.User, 2),
        new(3, 2, MessageRole.Assistant, 3),
        new(4, 2, MessageRole.Assistant, 3),
        new(5, 3, MessageRole.User, 4),
        new(6, 5, MessageRole.Assistant, 5),
        new(7, 4, MessageRole.User, 4),
        new(8, 7, MessageRole.Assistant, 5),
    ]);

    [Fact]
    public void PathRunsFromRootToMessage()
    {
        Assert.Equal([1, 2, 4, 7], Tree.PathTo(7));
        Assert.Empty(Tree.PathTo(null));
    }

    [Fact]
    public void AlternatesAreAssistantSiblings()
    {
        Assert.Equal([3, 4], Tree.AlternatesOf(4));
        Assert.Equal([5], Tree.AlternatesOf(5));
    }

    [Theory]
    [InlineData(6, 8, 2)]
    [InlineData(6, 5, 5)]
    [InlineData(3, 8, 2)]
    [InlineData(6, null, null)]
    public void CommonAncestorIsWherePathsSplit(int? first, int? second, int? expected)
        => Assert.Equal(expected, Tree.CommonAncestor(first, second));

    [Fact]
    public void SubtreeIncludesItsRoot() => Assert.Equal([4, 7, 8], Tree.Subtree(4).Order());

    [Fact]
    public void DroppingABranchKeepsItsFirstReplyAsAnAlternate()
        => Assert.Equal([7, 8], Tree.Unreachable([6]).Order());

    [Fact]
    public void NothingIsUnreachableWhileEveryLeafHasABranch() => Assert.Empty(Tree.Unreachable([6, 8]));
}
