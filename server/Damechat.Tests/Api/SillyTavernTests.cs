using System.Net;
using Damechat.Server.Features.Characters;
using Damechat.Server.Features.Chats;
using Damechat.Server.Features.Personas;
using Damechat.Server.Features.SillyTavern;

namespace Damechat.Tests.Api;

public class SillyTavernTests : ApiTest
{
    private const string Card = """{"name":"Mira","description":"A smuggler.","first_mes":"Hi"}""";
    private const string Greeting = """{"mes":"Hi","send_date":"2026-06-12T10:00:00.123Z","swipes":["Hi","Yo","Hey"],"swipe_id":0}""";
    private const string Message = """{"name":"Tom","is_user":true,"mes":"One","send_date":"2026-06-12T10:01:00Z"}""";
    private const string Chat = """{"chat_metadata":{}}""" + "\n" + Greeting;
    private const string Answered = Chat + "\n" + Message;
    private const string Branch = """{"chat_metadata":{"main_chat":"a"}}""" + "\n" + Greeting + "\n" + Message;

    [Fact]
    public async Task BringsACharacterWithItsChats()
    {
        var summary = await ImportAsync("Mira.png", Card, ("a.jsonl", Answered.Replace("One", "Zero")), ("a - Branch #1.jsonl", Branch), ("bad.jsonl", "nope"));

        Assert.Equal((true, 1), (summary.IsNewCharacter, summary.Chats));
        Assert.Equal(["bad.jsonl"], summary.UnreadableChats);

        var listed = Assert.Single(await GetAsync<List<ChatListItem>>("/chats"));
        Assert.Equal([("Main", 2, 0), ("Branch #1", 2, 1)], listed.Branches.Select(branch => (branch.Name, branch.MessageCount, branch.ForkPosition)));

        var chat = await GetChatAsync(listed.Id);
        Assert.Equal(("Mira", "Tom"), (chat.Character.Name, chat.Persona?.Name));
        Assert.Equal((chat.Branches[0].Id, 1), (chat.Branches[1].ParentBranchId!.Value, chat.Branches[1].ForkPosition));

        var messages = await GetMessagesAsync(chat.Branches[1].Id);
        Assert.Equal(["Hi", "One"], messages.Select(m => m.Content));
        Assert.Equal([messages[0].Id, messages[0].Id + 1, messages[0].Id + 2], messages[0].Alternates);
    }

    [Fact]
    public async Task ImportingAgainOnlyAddsWhatIsMissing()
    {
        await ImportAsync("Mira.png", Card, ("a.jsonl", Answered));

        var summary = await ImportAsync("Mira.png", Card, ("a.jsonl", Answered), ("b.jsonl", Answered.Replace("10:00", "11:00")));

        Assert.Equal((false, 1), (summary.IsNewCharacter, summary.Chats));
        Assert.Single(await GetAsync<List<CharacterListItem>>("/characters"));
        Assert.Single(await GetAsync<List<PersonaDto>>("/personas"));
    }

    [Fact]
    public async Task KeepsTheOrderOfSwipes()
    {
        var picked = Answered.Replace("\"swipe_id\":0", "\"swipe_id\":2").Replace("\"mes\":\"Hi\"", "\"mes\":\"Hey\"");
        await ImportAsync("Mira.png", Card, ("a.jsonl", picked));

        var chat = Assert.Single(await GetAsync<List<ChatListItem>>("/chats"));
        var greeting = (await GetMessagesAsync(chat.Branches[0].Id))[0];
        var alternates = await Task.WhenAll(greeting.Alternates.Select(id => GetAsync<MessageDto>($"/messages/{id}")));
        Assert.Equal(["Hi", "Yo", "Hey"], alternates.Select(m => m.Content));
        Assert.Equal("Hey", greeting.Content);
    }

    [Fact]
    public async Task LeavesOutChatsTheUserNeverWroteIn()
    {
        Assert.Equal(0, (await ImportAsync("Mira.png", Card, ("a.jsonl", Chat))).Chats);
        Assert.Empty(await GetAsync<List<ChatListItem>>("/chats"));
    }

    [Fact]
    public async Task NamesakesStayApart()
    {
        await ImportAsync("Mira.png", Card, ("a.jsonl", Answered));

        Assert.True((await ImportAsync("Mira1.png", Card, ("a.jsonl", Answered))).IsNewCharacter);

        var chats = await GetAsync<List<ChatListItem>>("/chats");
        Assert.Equal(2, chats.DistinctBy(chat => chat.Character.Id).Count());
    }

    [Theory]
    [InlineData("A smuggler.", false)]
    [InlineData("A baker.", true)]
    public async Task ReusesACharacterWithTheSameContent(string description, bool isNew)
    {
        await PostAsync<CharacterDto>("/characters", new { name = "Mira", description, greetings = new[] { "Hi" }, lorebookIds = Array.Empty<int>() });

        Assert.Equal(isNew, (await ImportAsync("Mira.png", Card)).IsNewCharacter);
    }

    [Fact]
    public async Task RejectsOtherImages()
    {
        using var response = await SendFormAsync("Mira.png", "nope");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Mira.png", await response.Content.ReadAsStringAsync());
    }

    private async Task<ImportSummary> ImportAsync(string cardName, string card, params (string Name, string Content)[] chats)
    {
        using var response = await SendFormAsync(cardName, card, chats);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<ImportSummary>(Json))!;
    }

    private async Task<HttpResponseMessage> SendFormAsync(string cardName, string card, params (string Name, string Content)[] chats)
    {
        using var form = new MultipartFormDataContent { { new StringContent(card), "card", cardName } };
        foreach (var (name, content) in chats)
            form.Add(new StringContent(content), "chats", name);

        return await Http.PostAsync("/api/sillytavern/characters", form);
    }
}
