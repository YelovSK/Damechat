namespace Damechat.Core.Chats;

public readonly record struct MessageNode(int Id, int? ParentId, MessageRole Role, int Position);

/// <summary>The shape of a chat without its text, which is all that navigating and pruning branches needs.</summary>
public sealed class MessageTree
{
    private readonly Dictionary<int, MessageNode> _nodes;

    public MessageTree(IEnumerable<MessageNode> nodes)
    {
        _nodes = nodes.ToDictionary(node => node.Id);
    }

    // Only on demand, because walking up doesn't need it.
    private ILookup<int?, MessageNode> Children => field ??= _nodes.Values.OrderBy(node => node.Id).ToLookup(node => node.ParentId);

    public bool Contains(int id) => _nodes.ContainsKey(id);

    public int? ParentOf(int id) => _nodes[id].ParentId;

    /// <summary>How long the path to <paramref name="id"/> is. Zero for null.</summary>
    public int PositionOf(int? id) => id is { } message ? _nodes[message].Position : 0;

    /// <summary>Ids from the root to <paramref name="id"/>, both included. Empty for null.</summary>
    public List<int> PathTo(int? id)
    {
        var path = new List<int>();
        for (var current = id; current is { } step; current = _nodes[step].ParentId)
            path.Add(step);

        path.Reverse();
        return path;
    }

    /// <summary>The replies competing for the same spot, oldest first, including <paramref name="id"/> itself.</summary>
    public List<int> AlternatesOf(int id)
    {
        var node = _nodes[id];
        return node.Role == MessageRole.Assistant
            ? [.. AssistantChildren(node.ParentId)]
            : [id];
    }

    /// <summary><paramref name="id"/> and everything below it.</summary>
    public HashSet<int> Subtree(int id)
    {
        var subtree = new HashSet<int>();
        var pending = new Stack<int>([id]);
        while (pending.TryPop(out var current))
        {
            subtree.Add(current);
            foreach (var child in Children[current])
                pending.Push(child.Id);
        }

        return subtree;
    }

    /// <summary>The last message both paths share, or null when they differ from the start.</summary>
    public int? CommonAncestor(int? first, int? second)
    {
        while (first != second)
        {
            if (PositionOf(first) >= PositionOf(second))
                first = ParentOf(first!.Value);
            else
                second = ParentOf(second!.Value);
        }

        return first;
    }

    /// <summary>Messages no branch needs. Unpicked alternates along a branch are still needed, since they can be swiped to.</summary>
    public HashSet<int> Unreachable(IEnumerable<int?> heads)
    {
        var onPath = heads.SelectMany(PathTo).ToHashSet();
        return _nodes.Values
            .Where(node => !onPath.Contains(node.Id) && !IsAlternateAlong(node, onPath))
            .Select(node => node.Id)
            .ToHashSet();
    }

    private static bool IsAlternateAlong(MessageNode node, HashSet<int> path)
        => node.Role == MessageRole.Assistant && (node.ParentId is not { } parent || path.Contains(parent));

    private IEnumerable<int> AssistantChildren(int? parentId)
        => Children[parentId].Where(child => child.Role == MessageRole.Assistant).Select(child => child.Id);
}
