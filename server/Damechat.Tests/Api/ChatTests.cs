using System.Net;
using Damechat.Server.Features.Chats;
using Damechat.Server.Features.Personas;

namespace Damechat.Tests.Api;

public class ChatTests : ApiTest
{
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
