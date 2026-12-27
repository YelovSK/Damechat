using System.Net;
using System.Text;
using Damechat.Core.Personas;
using Damechat.Server.Features.Characters;
using Damechat.Server.Features.Connections;
using Damechat.Server.Features.Lorebooks;

namespace Damechat.Tests.Api;

/// <summary>The things chats are made from.</summary>
public class LibraryTests : ApiTest
{
    [Fact]
    public async Task ImportsCardWithItsLorebook()
    {
        const string card = """{ "data": { "name": "Mira", "character_book": { "entries": [{ "keys": ["bar"], "content": "A bar." }] } } }""";
        using var response = await Http.PostAsync("/api/characters/import", new StringContent(card, Encoding.UTF8, "application/json"));

        var character = (await response.Content.ReadFromJsonAsync<CharacterDto>(Json))!;

        var lorebook = await GetAsync<LorebookDto>($"/lorebooks/{Assert.Single(character.LorebookIds)}");
        Assert.Equal("Mira's lore", lorebook.Name);
        Assert.Equal("A bar.", Assert.Single(lorebook.Entries).Content);
    }

    [Fact]
    public async Task AvatarIsServedWithItsRealType()
    {
        var chat = await CreateChatAsync();
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0];

        using var rejected = await Http.PutAsync($"/api/characters/{chat.CharacterId}/avatar", new StringContent("<svg/>"));
        using var accepted = await Http.PutAsync($"/api/characters/{chat.CharacterId}/avatar", new ByteArrayContent(jpeg));
        using var avatar = await Http.GetAsync($"/api/characters/{chat.CharacterId}/avatar");

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        Assert.Equal("image/jpeg", avatar.Content.Headers.ContentType!.MediaType);
        Assert.Equal(jpeg, await avatar.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task ApiKeyIsNeverReturnedAndSurvivesAnUpdateWithoutOne()
    {
        await CreateProfileAsync("a");
        Assert.DoesNotContain("secret", await Http.GetStringAsync("/api/connections"));
        var connection = Assert.Single(await GetAsync<List<ConnectionDto>>("/connections"));

        var updated = await SendAsync<ConnectionDto>(HttpMethod.Put, $"/connections/{connection.Id}", new { name = "New", baseUrl = "http://localhost/v2" });

        Assert.Equal(("New", true), (updated.Name, updated.HasApiKey));
    }

    [Fact]
    public async Task ThingsInUseCannotBeDeleted()
    {
        await CreateProfileAsync("a");
        var connection = Assert.Single(await GetAsync<List<ConnectionDto>>("/connections"));
        var chat = await CreateChatAsync();

        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Delete, $"/connections/{connection.Id}");
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Delete, $"/characters/{chat.CharacterId}");
    }

    [Fact]
    public async Task InvalidInputIsRejected()
    {
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/personas", new { name = "" });
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/personas", new { description = "Nameless" });
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, "/model-profiles", new { name = "a", model = "a", connectionId = 99 });
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Put, "/personas/99", new { name = "Tom" });

        Assert.Empty(await GetAsync<List<Persona>>("/personas"));
    }
}
