using Damechat.Core.Chats;

namespace Damechat.Tests.Chats;

public class BranchForkTests
{
    // 1 ─ 2 ─┬ 3 ─ 4 ─┬ 5
    //        │        └ 6
    //        └ 7
    private static readonly MessageTree Tree = new(
        new (int Id, int? Parent)[] { (1, null), (2, 1), (3, 2), (4, 3), (5, 4), (6, 4), (7, 2) }
            .Select(node => new MessageNode(node.Id, node.Parent, MessageRole.User)));

    [Theory]
    [InlineData(6, 2, 4)]
    [InlineData(4, 2, 4)]
    [InlineData(7, 1, 2)]
    [InlineData(1, 1, 1)]
    [InlineData(null, 1, 0)]
    public void BelongsToTheBranchThatHasTheLastSharedMessage(int? head, int parent, int position)
    {
        var branches = new Branch[]
        {
            new() { Id = 1, HeadMessageId = 2 },
            new() { Id = 2, HeadMessageId = 5, ParentBranchId = 1 },
            new() { Id = 3, HeadMessageId = head, ParentBranchId = 2 },
        }.ToDictionary(branch => branch.Id);

        var fork = BranchFork.Of(branches[3], branches, Tree);

        Assert.Equal((parent, position), (fork.ParentBranchId!.Value, fork.Position));
        Assert.Null(BranchFork.Of(branches[1], branches, Tree).ParentBranchId);
    }
}
