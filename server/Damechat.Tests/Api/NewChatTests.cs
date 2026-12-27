using System.Net;
using Damechat.Core.Chats;
using Damechat.Server.Features.Characters;
using Damechat.Server.Features.Chats;
using Damechat.Server.Features.Personas;
using Damechat.Server.Features.Replies;

namespace Damechat.Tests.Api;

public class NewChatTests : ApiTest
{
    private int _character;
    private int _persona;

    public override async Task InitializeAsync()
    {
        var greetings = new[] { "Hi {{user}}.", "Yo {{user}}." };
        _character = (await PostAsync<CharacterDto>("/characters", new { name = "Mira", greetings, lorebookIds = Array.Empty<int>() })).Id;
        _persona = (await PostAsync<PersonaDto>("/personas", new { name = "Tom" })).Id;
    }

    [Fact]
    public async Task LookingAtANewChatSavesNothing()
    {
        var preview = await GetAsync<NewChatDto>($"/characters/{_character}/new-chat?personaId={_persona}");

        Assert.Equal("Mira", preview.Character.Name);
        Assert.Equal(["Hi Tom.", "Yo Tom."], preview.Greetings);
        Assert.Equal(["Hi User.", "Yo User."], (await GetAsync<NewChatDto>($"/characters/{_character}/new-chat")).Greetings);
        await AssertNoChatsAsync();
    }

    [Fact]
    public async Task TheFirstMessageCreatesTheChat()
    {
        var profile = await CreateProfileAsync("a");

        var id = await PostAsync<int>("/chats", Input(greeting: 1, profiles: profile));

        var chat = await GetChatAsync(id);
        Assert.Equal(("One", "Tom"), (chat.Title, chat.Persona?.Name));
        var branch = Assert.Single(chat.Branches);
        await WaitForRepliesAsync(new StartedReplies([branch.HeadMessageId!.Value]));

        var messages = await GetMessagesAsync(branch.Id);
        Assert.Equal(["Yo Tom.", "One", "Hello from a"], messages.Select(m => m.Content));
        Assert.Equal((2, MessageStatus.Complete), (messages[0].Alternates.Count, messages[2].Status));
    }

    [Fact]
    public async Task NothingIsLeftBehindWhenItCantStart()
    {
        await AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "/chats", Input());

        var profile = await CreateProfileAsync("a");
        await AssertStatusAsync(HttpStatusCode.NotFound, HttpMethod.Post, "/chats", Input(greeting: 2, profiles: profile));
        await AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Post, "/chats", Input(preset: 99, profiles: profile));

        await AssertNoChatsAsync();
    }

    private object Input(int greeting = 0, int? preset = null, params int[] profiles)
        => new { characterId = _character, greeting, personaId = _persona, presetId = preset, content = "One", modelProfileIds = profiles };

    private async Task AssertNoChatsAsync() => Assert.Empty(await GetAsync<List<ChatListItem>>("/chats"));
}
