using Damechat.Core.Characters;
using Damechat.Core.Personas;
using Damechat.Core.Prompts;

namespace Damechat.Core.Chats.Import;

/// <summary>Turns files that repeat each other's messages back into trees.</summary>
public static class ChatMerger
{
    private const string MainBranchName = "Main";

    /// <summary>One chat for all files with the same start. Each file becomes a branch. Undated files stay on their own.</summary>
    public static List<Chat> Merge(IEnumerable<SillyTavernChat> files, Character character, IReadOnlyCollection<Persona> personas) =>
    [
        .. files
            .Where(file => file.Messages.Count > 0)
            .GroupBy(file => (file.StartedAt, Undated: file.IsDated ? null : file))
            .Select(group => MergeChat([.. group], character, personas)),
    ];

    private static Chat MergeChat(List<SillyTavernChat> files, Character character, IReadOnlyCollection<Persona> personas)
    {
        var userName = files.Select(file => file.UserName).FirstOrDefault(name => name is not null);
        var chat = new Chat
        {
            Character = character,
            Persona = personas.FirstOrDefault(persona => persona.Name.Equals(userName, StringComparison.OrdinalIgnoreCase)),
            CreatedAt = files[0].StartedAt,
            UpdatedAt = files.Max(file => file.EndedAt),
        };

        var tree = new TreeBuilder(chat, new Macros(character.Name, userName));
        var lines = new List<StoryLine>();
        var paths = files
            .OrderBy(file => file.BranchName is not null)
            .ThenBy(file => file.EndedAt)
            .Select(file => (File: file, Path: tree.Add(file.Messages)))
            .ToList();

        foreach (var (file, path) in paths.Where(line => !paths.Exists(other => EndsInSwipeOf(line.Path, other.Path))))
        {
            // The files do name their parent, but SillyTavern reuses names, so those can even form a loop.
            // On a tie the newest wins, because people tend to branch off the branch they are in.
            var parent = lines.AsEnumerable().Reverse().MaxBy(line => line.SharedLength(path));
            var firstOwn = Math.Min(parent?.SharedLength(path) ?? 0, path.Count - 1);
            var branch = new Branch
            {
                Name = file.BranchName ?? MainBranchName,
                HeadMessage = path[^1],
                ParentBranch = parent?.Branch,
                CreatedAt = path[firstOwn].CreatedAt,
                UpdatedAt = file.EndedAt,
            };

            lines.Add(new StoryLine(branch, path));
            chat.Branches.Add(branch);
        }

        chat.Title = lines[0].Path.Find(message => message.Role == MessageRole.User) is { } first
            ? ChatTitle.FromMessage(first.Content)
            : null;

        return chat;
    }

    /// <summary>
    /// Whether <paramref name="other"/> goes on from the last reply of <paramref name="path"/> or an alternate of it.
    /// The reply can then be found among the swipes there, so it needs no branch.
    /// </summary>
    private static bool EndsInSwipeOf(List<Message> path, List<Message> other)
    {
        if (other.Count <= path.Count)
            return false;

        var last = path[^1];
        var counterpart = other[path.Count - 1];
        return last.Role == MessageRole.Assistant && counterpart.Role == MessageRole.Assistant && last.Parent == counterpart.Parent;
    }

    private sealed record StoryLine(Branch Branch, List<Message> Path)
    {
        public int SharedLength(List<Message> other) => Path.Zip(other).TakeWhile(pair => pair.First == pair.Second).Count();
    }

    private sealed class TreeBuilder(Chat chat, Macros macros)
    {
        private readonly Dictionary<(Message? Parent, MessageRole Role, string Content), Message> _messages = [];

        /// <summary>Adds what the tree doesn't have yet and returns the path of picked messages.</summary>
        public List<Message> Add(IEnumerable<ImportedMessage> messages)
        {
            var path = new List<Message>();
            foreach (var message in messages)
            {
                var parent = path.LastOrDefault();
                var alternates = message.Alternates.Select(text => GetOrAdd(parent, message.Role, text)).ToList();
                path.Add(alternates[message.Picked]);
            }

            return path;
        }

        private Message GetOrAdd(Message? parent, MessageRole role, ImportedText text)
        {
            var content = macros.Expand(text.Content).Trim();
            if (_messages.TryGetValue((parent, role, content), out var known))
                return known;

            var message = new Message
            {
                Parent = parent,
                Position = (parent?.Position ?? 0) + 1,
                Role = role,
                Content = content,
                Generation = text.Generation,
                CreatedAt = text.CreatedAt,
            };

            _messages.Add((parent, role, content), message);
            chat.Messages.Add(message);
            return message;
        }
    }
}
