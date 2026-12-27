namespace Damechat.Core.Chats;

/// <summary>Where a branch splits off from another one.</summary>
/// <param name="ParentBranchId">Null for a branch that isn't split off.</param>
/// <param name="MessageId">The last shared message. Null if the branches differ from the start.</param>
/// <param name="Position">How many messages are shared.</param>
public readonly record struct BranchFork(int? ParentBranchId, int? MessageId, int Position)
{
    /// <summary>
    /// The parent is the branch that the last shared message belongs to. That can be further up than the branch it was
    /// split off from, which itself shares its beginning with others.
    /// </summary>
    public static BranchFork Of(Branch branch, IReadOnlyDictionary<int, Branch> branches, MessageTree tree)
    {
        if (branch.ParentBranchId is not { } id)
            return default;

        while (true)
        {
            var parent = branches[id];
            var message = tree.CommonAncestor(branch.HeadMessageId, parent.HeadMessageId);
            var position = tree.PathTo(message).Count;
            if (parent.ParentBranchId is not { } next || position > tree.PathTo(tree.CommonAncestor(parent.HeadMessageId, branches[next].HeadMessageId)).Count)
                return new BranchFork(id, message, position);

            id = next;
        }
    }
}
