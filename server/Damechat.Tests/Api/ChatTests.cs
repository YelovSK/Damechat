using System.Net;
using Damechat.Server.Features.Chats;
using Damechat.Server.Features.Personas;

namespace Damechat.Tests.Api;

public class ChatTests : ApiTest
{
    [Fact]
    public async Task ImportsEachSillyTavernChatOnce()
    {
        const string greeting = """{"mes":"Hi","send_date":"2026-06-12T10:00:00.123Z","swipes":["Hi","Yo","Hey"],"swipe_id":0}""";
        const string message = """{"is_user":true,"mes":"One","send_date":"2026-06-12T10:01:00Z"}""";
        (string, string)[] files =
        [
            ("a.jsonl", """{"chat_metadata":{}}""" + "\n" + greeting),
            ("a - Branch #1.jsonl", """{"chat_metadata":{"main_chat":"a"}}""" + "\n" + greeting + "\n" + message),
        ];
        var character = (await CreateChatAsync()).Character.Id;

        Assert.Equal(new ImportedChats(1, 2, 0), await ImportAsync(character, files));
        Assert.Equal(new ImportedChats(0, 0, 1), await ImportAsync(character, files));

        var imported = (await GetAsync<List<ChatListItem>>("/chats")).Single(chat => chat.BranchCount == 2);
        var branches = (await GetChatAsync(imported.Id)).Branches;
        Assert.Equal((branches[0].Id, 1), (branches[1].ParentBranchId!.Value, branches[1].ForkPosition));
        var messages = await GetMessagesAsync(branches[1].Id);
        Assert.Equal(["Hi", "One"], messages.Select(m => m.Content));
        Assert.Equal([messages[0].Id, messages[0].Id + 1, messages[0].Id + 2], messages[0].Alternates);
    }

    private async Task<ImportedChats> ImportAsync(int characterId, IEnumerable<(string Name, string Content)> files)
    {
        using var form = new MultipartFormDataContent();
        foreach (var (name, content) in files)
            form.Add(new StringContent(content), "files", name);

        using var response = await Http.PostAsync($"/api/characters/{characterId}/chats/import", form);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<ImportedChats>(Json))!;
    }

    [Fact]
    public async Task ChangingThePersonaLeavesAnUntitledChatUntitled()
    {
        var chat = await CreateChatAsync();
        var persona = await PostAsync<PersonaDto>("/personas", new { name = "Tom" });

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Put, $"/chats/{chat.Id}/persona", new { personaId = persona.Id });
        Assert.Equal((null, persona.Id), await TitleAndPersonaAsync(chat.Id));

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Put, $"/chats/{chat.Id}/name", new { name = "Docks" });
        Assert.Equal(("Docks", persona.Id), await TitleAndPersonaAsync(chat.Id));
    }

    [Fact]
    public async Task CostCoversEveryReplyIncludingAlternates()
    {
        var profile = await CreateProfileAsync("a");
        var chat = await CreateChatAsync("Hi.");
        Assert.Equal(0, chat.Cost);

        await SendMessageAsync(chat.Branches[0].Id, "One", profile, profile);

        Assert.Equal(0.02, (await GetChatAsync(chat.Id)).Cost, precision: 6);
    }

    private async Task<(string? Title, int? PersonaId)> TitleAndPersonaAsync(int id)
    {
        ChatDto chat = await GetChatAsync(id);
        return (chat.Title, chat.Persona?.Id);
    }
}
