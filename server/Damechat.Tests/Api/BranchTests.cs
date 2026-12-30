using System.Net;
using Damechat.Core.Chats;
using Damechat.Server.Data;
using Damechat.Server.Features.Chats;
using Damechat.Server.Features.Replies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Damechat.Tests.Api;

public class BranchTests : ApiTest
{
    private int _profile;

    public override async Task InitializeAsync() => _profile = await CreateProfileAsync("model");

    [Fact]
    public async Task ChatStartsWithGreetingsAsAlternates()
    {
        var chat = await CreateChatAsync("Hi {{user}}, I'm {{char}}.", "Go away.");

        var greeting = Assert.Single(await GetMessagesAsync(chat.Branches[0].Id));
        Assert.Equal("Hi User, I'm Mira.", greeting.Content);
        Assert.Equal(2, greeting.Alternates.Count);
    }

    [Fact]
    public async Task BranchesShareHistoryAndKnowWhereTheySplit()
    {
        var chat = await CreateChatAsync("Hi.");
        var main = chat.Branches[0].Id;
        var firstReply = Assert.Single(await SendMessageAsync(main, "One", _profile));
        await SendMessageAsync(main, "Two", _profile);

        var side = await BranchOffAsync(chat.Id, main, firstReply);
        await SendMessageAsync(side, "Something *else*", _profile);

        Assert.Equal(["Hi.", "One", "Hello from model", "Two", "Hello from model"], (await GetMessagesAsync(main)).Select(m => m.Content));
        Assert.Equal(["Hi.", "One", "Hello from model", "Something *else*", "Hello from model"], (await GetMessagesAsync(side)).Select(m => m.Content));

        chat = await GetChatAsync(chat.Id);
        Assert.Equal("One", chat.Title);
        var branch = chat.Branches.Single(b => b.Id == side);
        Assert.Equal(("Something else", main, firstReply, 3, 5, "Hello from model"), (branch.Name, branch.ParentBranchId, branch.ForkMessageId, branch.ForkPosition, branch.MessageCount, branch.Preview));
    }

    [Fact]
    public async Task ChatOpensOnTheGivenBranchOrTheOneUsedLast()
    {
        var chat = await CreateChatAsync("Hi.");
        var main = chat.Branches[0].Id;
        var reply = Assert.Single(await SendMessageAsync(main, "One", _profile));
        var side = await BranchOffAsync(chat.Id, main, reply);
        await SendMessageAsync(side, "Side", _profile);

        await AssertOpensAsync("", side);
        await AssertOpensAsync($"?branchId={main}", main);

        await SendMessageAsync(main, "Two", _profile);
        await AssertOpensAsync("", main);

        var other = await CreateChatAsync("Hi.");
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Get, $"/chats/{chat.Id}/open?branchId={other.Branches[0].Id}");

        async Task AssertOpensAsync(string query, int expected)
        {
            var opened = await GetAsync<OpenedChatDto>($"/chats/{chat.Id}/open{query}");
            Assert.Equal((chat.Id, expected), (opened.Chat.Id, opened.BranchId));
            Assert.Equal((await GetMessagesAsync(expected)).Select(m => m.Id), opened.History.Messages.Select(m => m.Id));
        }
    }

    [Fact]
    public async Task OnlyTheLatestReplyCanBeSwiped()
    {
        var chat = await CreateChatAsync("Hi.", "Yo.");
        var main = chat.Branches[0].Id;
        var greetings = (await GetMessagesAsync(main))[0].Alternates;

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Put, $"/branches/{main}/head", new { messageId = greetings[1] });
        Assert.Equal("Yo.", (await GetMessagesAsync(main))[0].Content);

        await SendMessageAsync(main, "One", _profile);
        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Put, $"/branches/{main}/head", new { messageId = greetings[0] });
        Assert.Equal(["Yo.", "One", "Hello from model"], (await GetMessagesAsync(main)).Select(m => m.Content));

        var other = await CreateChatAsync("Hi.");
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Put, $"/branches/{other.Branches[0].Id}/head", new { messageId = greetings[0] });
    }

    [Fact]
    public async Task AllAlternatesAreSentTogether()
    {
        var chat = await CreateChatAsync("Hi.", "Yo.");
        var greeting = Assert.Single(await GetMessagesAsync(chat.Branches[0].Id));

        var alternates = await GetAsync<List<MessageDto>>($"/messages/{greeting.Id}/alternates");

        Assert.Equal(["Hi.", "Yo."], alternates.Select(m => m.Content));
        Assert.All(alternates, alternate => Assert.Equal(greeting.Alternates, alternate.Alternates));
    }

    [Fact]
    public async Task MessageGoesOnFromTheAlternateItNames()
    {
        var chat = await CreateChatAsync("Hi.", "Yo.", "Hey.");
        var main = chat.Branches[0].Id;
        var greetings = (await GetMessagesAsync(main))[0].Alternates;

        await WaitForRepliesAsync(await PostAsync<StartedReplies>($"/branches/{main}/messages", new { content = "One", modelProfileIds = new[] { _profile }, after = greetings[1] }));
        Assert.Equal(["Yo.", "One", "Hello from model"], (await GetMessagesAsync(main)).Select(m => m.Content));

        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"/branches/{main}/messages", new { content = "Two", modelProfileIds = new[] { _profile }, after = greetings[2] });
    }

    [Fact]
    public async Task OnlyWhatFollowsAKnownMessageIsSent()
    {
        var chat = await CreateChatAsync("Hi.");
        var main = chat.Branches[0].Id;
        var first = (await SendMessageAsync(main, "One", _profile))[0];
        var replies = await SendMessageAsync(main, "Two", _profile, _profile);
        var second = (await GetMessagesAsync(main))[3].Id;

        await AssertSentAsync(first, [second, replies[0]]);
        await AssertSentAsync(second, [replies[0]]);
        await AssertSentAsync(replies[0], []);

        await SendAsync(HttpMethod.Put, $"/branches/{main}/head", new { messageId = replies[1] });
        await AssertSentAsync(replies[0], [replies[1]], after: second);

        var reroll = await PostAsync<StartedReplies>($"/branches/{main}/replies", new { modelProfileIds = new[] { _profile } });
        await WaitForRepliesAsync(reroll);
        await AssertSentAsync(second, reroll.MessageIds);

        await SendAsync(HttpMethod.Delete, $"/branches/{main}/messages/{second}");
        await AssertSentAsync(first, []);
        await AssertSentAsync(second, (await GetMessagesAsync(main)).Select(m => m.Id), after: null);

        async Task AssertSentAsync(int known, IEnumerable<int> expected, int? after = -1)
        {
            var history = await GetAsync<BranchHistory>($"/branches/{main}/messages?after={known}");
            Assert.Equal(after == -1 ? known : after, history.After);
            Assert.Equal(expected, history.Messages.Select(m => m.Id));
        }
    }

    [Fact]
    public async Task DeletingABranchKeepsWhatOthersUse()
    {
        var chat = await CreateChatAsync("Hi.");
        var main = chat.Branches[0].Id;
        var reply = Assert.Single(await SendMessageAsync(main, "One", _profile));
        var side = await BranchOffAsync(chat.Id, main, reply);
        await SendMessageAsync(side, "Side", _profile);
        var nested = await BranchOffAsync(chat.Id, side, reply);

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/branches/{side}");

        chat = await GetChatAsync(chat.Id);
        Assert.Equal([main, nested], chat.Branches.Select(b => b.Id));
        Assert.Equal(main, chat.Branches[1].ParentBranchId);
        Assert.Equal(3, await CountMessagesAsync());

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/branches/{main}");
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Delete, $"/branches/{nested}");
    }

    [Fact]
    public async Task DeletingAMessageRewindsTheBranchUnlessAnotherNeedsIt()
    {
        var chat = await CreateChatAsync("Hi.");
        var main = chat.Branches[0].Id;
        var replies = await SendMessageAsync(main, "One", _profile, _profile);
        var side = await BranchOffAsync(chat.Id, main, replies[1]);

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/branches/{main}/messages/{replies[0]}");
        Assert.Equal(replies[1], (await GetMessagesAsync(main))[^1].Id);
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Delete, $"/branches/{main}/messages/{replies[1]}");

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/branches/{side}");
        var userMessage = (await GetMessagesAsync(main))[1].Id;
        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/branches/{main}/messages/{userMessage}");
        Assert.Equal("Hi.", Assert.Single(await GetMessagesAsync(main)).Content);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public async Task DeletingAnAlternateShowsTheOneNextToIt(int deleted, int shown)
    {
        var chat = await CreateChatAsync("Hi.");
        var main = chat.Branches[0].Id;
        var replies = await SendMessageAsync(main, "One", _profile, _profile, _profile);
        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Put, $"/branches/{main}/head", new { messageId = replies[deleted] });

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/branches/{main}/messages/{replies[deleted]}");

        Assert.Equal(replies[shown], (await GetMessagesAsync(main))[^1].Id);
    }

    [Fact]
    public async Task EditingChangesTheMessageInPlace()
    {
        var chat = await CreateChatAsync("Hi.");
        var main = chat.Branches[0].Id;
        var greeting = (await GetMessagesAsync(main))[0];

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Put, $"/messages/{greeting.Id}", new { content = "Hey." });

        Assert.Equal("Hey.", Assert.Single(await GetMessagesAsync(main)).Content);
    }

    [Fact]
    public async Task VeryLongChatsCanBeReadAndDeleted()
    {
        const int length = 3_000;
        var chat = await CreateChatAsync();
        var main = chat.Branches[0].Id;
        using (var scope = Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DamechatDbContext>();
            Message? last = null;
            for (var i = 0; i < length; i++)
                db.Messages.Add(last = new Message { ChatId = chat.Id, Role = MessageRole.User, Content = $"{i}", Parent = last, Position = i + 1 });

            (await db.Branches.SingleAsync()).HeadMessage = last;
            await db.SaveChangesAsync();
        }

        Assert.Equal(Enumerable.Range(0, length).Select(i => $"{i}"), (await GetMessagesAsync(main)).Select(m => m.Content));
        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/chats/{chat.Id}");
        Assert.Equal(0, await CountMessagesAsync());
    }

    private async Task<int> CountMessagesAsync()
    {
        using var scope = Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<DamechatDbContext>().Messages.CountAsync();
    }
}
