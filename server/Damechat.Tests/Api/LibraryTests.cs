using System.Net;
using System.Text;
using Damechat.Core.Avatars;
using Damechat.Server.Features.Characters;
using Damechat.Server.Features.Connections;
using Damechat.Server.Features.Lorebooks;
using Damechat.Server.Features.Personas;
using PhotoSauce.MagicScaler;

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

        using var rejected = await Http.PutAsync($"/api/characters/{chat.Character.Id}/avatar", new StringContent("<svg/>"));
        using var damaged = await Http.PutAsync($"/api/characters/{chat.Character.Id}/avatar", new ByteArrayContent(TestImages.Png[..20]));
        using var accepted = await Http.PutAsync($"/api/characters/{chat.Character.Id}/avatar", new ByteArrayContent(TestImages.Png));
        using var avatar = await Http.GetAsync($"/api/characters/{chat.Character.Id}/avatar");

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, damaged.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        Assert.Equal("image/png", avatar.Content.Headers.ContentType!.MediaType);
        Assert.Equal(TestImages.Png, await avatar.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task AvatarFilesGoAwayWithTheirAvatars()
    {
        var persona = await PostAsync<PersonaDto>("/personas", new { name = "Tom" });
        using var first = await Http.PutAsync($"/api/personas/{persona.Id}/avatar", new ByteArrayContent(TestImages.Png));
        var firstFile = Assert.Single(AvatarFiles);

        using var second = await Http.PutAsync($"/api/personas/{persona.Id}/avatar", new ByteArrayContent(TestImages.Png));
        Assert.NotEqual(firstFile, Assert.Single(AvatarFiles));

        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/personas/{persona.Id}");
        Assert.Empty(AvatarFiles);
    }

    [Fact]
    public async Task ImportsCardImageAsTheAvatar()
    {
        var card = TestImages.PngWithText("chara", Convert.ToBase64String("""{ "name": "Mira" }"""u8));
        using var response = await Http.PostAsync("/api/characters/import", new ByteArrayContent(card));
        var character = (await response.Content.ReadFromJsonAsync<CharacterDto>(Json))!;

        Assert.Equal(card, await Http.GetByteArrayAsync(character.AvatarUrl));
        await AssertStatusAsync(HttpStatusCode.NoContent, HttpMethod.Delete, $"/characters/{character.Id}");
        Assert.Empty(AvatarFiles);
    }

    [Fact]
    public async Task ChatsShowWhoIsTalking()
    {
        var persona = await PostAsync<PersonaDto>("/personas", new { name = "Tom" });
        Assert.Null(persona.ThumbnailUrl);
        using var upload = await Http.PutAsync($"/api/personas/{persona.Id}/avatar", new ByteArrayContent(TestImages.Png));
        Assert.Equal(HttpStatusCode.NoContent, upload.StatusCode);
        var chat = await CreateChatAsync();

        await SendAsync(HttpMethod.Put, $"/chats/{chat.Id}/persona", new { personaId = persona.Id });

        chat = await GetChatAsync(chat.Id);
        Assert.Equal(("Mira", null), (chat.Character.Name, chat.Character.ThumbnailUrl));
        Assert.Equal("Tom", chat.Persona!.Name);
        using var thumbnail = await Http.GetAsync(chat.Persona.ThumbnailUrl);
        Assert.Equal("webp", AvatarImage.DetectFormat(await thumbnail.Content.ReadAsByteArrayAsync()));
    }

    [Fact]
    public async Task ThumbnailsComeInTheRequestedSize()
    {
        var persona = await PostAsync<PersonaDto>("/personas", new { name = "Tom" });
        using var upload = await Http.PutAsync($"/api/personas/{persona.Id}/avatar", new ByteArrayContent(TestImages.Png));

        var thumbnail = await Http.GetByteArrayAsync($"/api/personas/{persona.Id}/thumbnail?width=31&height=45");

        var frame = Assert.Single(ImageFileInfo.Load(thumbnail).Frames);
        Assert.Equal((31, 45), (frame.Width, frame.Height));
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
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Delete, $"/characters/{chat.Character.Id}");
    }

    [Theory]
    [InlineData(4_000, 4_000)]
    [InlineData(1_000, null)]
    public async Task ProfilesNeedRoomForThePrompt(int contextTokens, int? maxOutputTokens)
    {
        await CreateProfileAsync("a");
        var connection = Assert.Single(await GetAsync<List<ConnectionDto>>("/connections"));

        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/model-profiles",
            new { name = "b", model = "b", connectionId = connection.Id, contextTokens, maxOutputTokens });

        Assert.Single(await GetAsync<List<ModelProfileDto>>("/model-profiles"));
    }

    [Fact]
    public async Task InvalidInputIsRejected()
    {
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/personas", new { name = "" });
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/personas", new { description = "Nameless" });
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, "/model-profiles", new { name = "a", model = "a", connectionId = 99 });
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Put, "/personas/99", new { name = "Tom" });

        Assert.Empty(await GetAsync<List<PersonaDto>>("/personas"));
    }
}
