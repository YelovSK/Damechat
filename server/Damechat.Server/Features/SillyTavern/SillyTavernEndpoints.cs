using Damechat.Core.Results;
using Damechat.Server.Http;
using Microsoft.AspNetCore.Mvc;

namespace Damechat.Server.Features.SillyTavern;

public static class SillyTavernEndpoints
{
    private const long MaxImportBytes = 128 * 1024 * 1024;

    public static void MapSillyTavern(this IEndpointRouteBuilder api)
    {
        // A form with the character's "card" and all of its "chats", because a chat's branches are spread over several files.
        api.MapPost("/sillytavern/characters", async (IFormFileCollection files, SillyTavernImporter importer, CancellationToken ct) =>
                files.GetFile("card") is { } card
                    ? (await importer.ImportAsync(card, files.GetFiles("chats"), ct)).ToHttp()
                    : ((Result)Error.Invalid("The character card is missing.")).ToHttp())
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(MaxImportBytes));
    }
}
