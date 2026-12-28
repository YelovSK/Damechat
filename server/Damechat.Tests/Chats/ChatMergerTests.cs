using System.Text;
using Damechat.Core.Characters;
using Damechat.Core.Chats;
using Damechat.Core.Chats.Import;
using Damechat.Core.Personas;

namespace Damechat.Tests.Chats;

public class ChatMergerTests
{
    private const string Header = """{"chat_metadata":{}}""";
    private const string BranchHeader = """{"chat_metadata":{"main_chat":"x"}}""";
    private const string Greeting = """{"mes":"Hi, Tom.","send_date":"2026-06-12T10:00:00.000Z","swipe_id":0,"swipes":["Hi, {{user}}.","{{char}} nods."],"swipe_info":[{},{}]}""";

    [Fact]
    public void BranchesShareTheirMessages()
    {
        var chat = Assert.Single(Merge(
            ("Mira - 1 - Branch #2.jsonl", [BranchHeader, Greeting, User("One", 1), Reply("A", 2), User("Three", 5)]),
            ("Mira - 1 - Branch #1.jsonl", [BranchHeader, Greeting, User("One", 1), Reply("A", 2), User("Two", 4)]),
            ("Mira - 1.jsonl", [Header, Greeting, User("One", 1), Reply("B", 8), User("Zero", 9)])));

        Assert.Equal(["Main", "Branch #1", "Branch #2"], chat.Branches.Select(branch => branch.Name));
        Assert.Equal([null, chat.Branches[0], chat.Branches[1]], chat.Branches.Select(branch => branch.ParentBranch));
        Assert.Equal(["Hi, Tom.", "Mira nods.", "One", "B", "Zero", "A", "Two", "Three"], chat.Messages.Select(message => message.Content));
        Assert.Equal(["Hi, Tom.", "One", "A", "Three"], PathTo(chat.Branches[2].HeadMessage));
        Assert.Equal(("One", "tom"), (chat.Title, chat.Persona?.Name));
        Assert.Equal(new DateTime(2026, 6, 12, 10, 9, 0, DateTimeKind.Utc), chat.UpdatedAt);
    }

    [Theory]
    [InlineData("A", new[] { "A", "B" })]
    [InlineData("B", new[] { "B" })]
    public void AFileThatOnlyAddsASwipeIsNoBranch(string lastReply, string[] swipes)
    {
        var chat = Assert.Single(Merge(
            ("Mira - 1.jsonl", [Header, Greeting, User("One", 1), Reply(lastReply, 2)]),
            ("Mira - 1 - Branch #1.jsonl", [BranchHeader, Greeting, User("One", 1), Reply("B", 3), User("Two", 4)])));

        var branch = Assert.Single(chat.Branches);
        Assert.Equal(("Branch #1", null), (branch.Name, branch.ParentBranch));
        Assert.Equal(["Hi, Tom.", "One", "B", "Two"], PathTo(branch.HeadMessage));
        Assert.Equal(swipes, chat.Messages.Where(message => message.Parent?.Content == "One").Select(message => message.Content));
    }

    [Fact]
    public void ChatsWithTheSameGreetingStayApart()
    {
        var chats = Merge(
            ("a.jsonl", [Header, Greeting]),
            ("b.jsonl", [Header, Greeting.Replace("10:00", "11:00")]),
            ("empty.jsonl", [Header]));

        Assert.Equal(2, chats.Count);
    }

    [Fact]
    public void ChatsWithoutDatesStayApart()
    {
        const string undated = """{"mes":"Hey"}""";

        Assert.Equal(2, Merge(("a.jsonl", [Header, undated]), ("b.jsonl", [Header, undated])).Count);
        Assert.Equal(2, Merge(("a.jsonl", [Header, undated, User("One", 1)]), ("b.jsonl", [Header, undated, User("One", 2)])).Count);
    }

    [Theory]
    [InlineData("1781258707123", 2026)]
    [InlineData("9223372036854775807", 1970)]
    public void UnderstandsNumericDates(string date, int year)
    {
        var chat = Assert.Single(Merge(("a.jsonl", [Header, $$"""{"mes":"Hey","send_date":{{date}}}"""])));

        Assert.Equal(year, chat.CreatedAt.Year);
    }

    [Fact]
    public void KeepsHowRepliesWereMade()
    {
        var chat = Assert.Single(Merge(("a.jsonl",
        [
            Header,
            """{"mes":"Hey","send_date":"2026-06-12T10:00:00Z","gen_started":"2026-06-12T10:00:00.000Z","gen_finished":"2026-06-12T10:00:04.500Z","extra":{"model":"a/b","reasoning":" Hm. ","time_to_first_token":1200}}""",
        ])));

        var generation = Assert.Single(chat.Messages).Generation!;
        Assert.Equal(("a/b", "Hm.", 1200, 4500), (generation.Model, generation.Reasoning, generation.FirstTokenMs, generation.TotalMs));
    }

    [Theory]
    [InlineData("2026-06-12@10h05m07s123ms")]
    [InlineData("2026-6-12 @10h 5m 7s 123ms")]
    [InlineData("June 12, 2026 10:05am")]
    public void UnderstandsOldDates(string date)
    {
        var chat = Assert.Single(Merge(("a.jsonl", [Header, $$"""{"mes":"Hey","send_date":"{{date}}"}"""])));

        var local = chat.CreatedAt.ToLocalTime();
        Assert.Equal((2026, 6, 12, 10, 5), (local.Year, local.Month, local.Day, local.Hour, local.Minute));
    }

    [Theory]
    [InlineData("")]
    [InlineData("nope")]
    [InlineData("[]")]
    [InlineData("""{"name":"Mira"}""")]
    public void RejectsOtherFiles(string file) => Assert.Null(SillyTavernChat.Read("a.jsonl", Encoding.UTF8.GetBytes(file)));

    private static List<Chat> Merge(params (string Name, string[] Lines)[] files) => ChatMerger.Merge(
        files.Select(file => SillyTavernChat.Read(file.Name, Encoding.UTF8.GetBytes(string.Join("\r\n", file.Lines)))!),
        new Character { Name = "Mira" },
        [new Persona { Name = "Tom B" }, new Persona { Name = "tom" }]);

    private static string User(string text, int minute) => $$"""{"name":"Tom","is_user":true,"mes":"{{text}}","send_date":"2026-06-12T10:0{{minute}}:00Z"}""";

    private static string Reply(string text, int minute) => $$"""{"name":"Mira","mes":"{{text}}","send_date":"2026-06-12T10:0{{minute}}:00Z"}""";

    private static List<string> PathTo(Message? message)
    {
        var path = new List<string>();
        for (; message is not null; message = message.Parent)
            path.Insert(0, message.Content);

        return path;
    }
}
