using Damechat.Core.Characters;
using Damechat.Core.Results;
using Damechat.Server.Http;

namespace Damechat.Server.Features.Characters;

public static class CharacterEndpoints
{
    public static void MapCharacters(this IEndpointRouteBuilder api)
    {
        var characters = api.MapGroup("/characters");

        characters.MapGet("/", (CharacterService service, CancellationToken ct) => service.ListAsync(ct));
        characters.MapGet("/{id:int}", (int id, CharacterService service) => service.GetAsync(id).ToHttp());
        characters.MapPost("/", (CharacterInput input, CharacterService service) => service.CreateAsync(input));
        characters.MapPut("/{id:int}", (int id, CharacterInput input, CharacterService service) => service.UpdateAsync(id, input).ToHttp());
        characters.MapDelete("/{id:int}", (int id, CharacterService service) => service.DeleteAsync(id).ToHttp());

        // Files are sent as the raw request body.
        characters.MapPost("/import", async (Stream body, CharacterService service, CancellationToken ct) =>
            (await service.ImportAsync(await ReadAsync(body, ct))).ToHttp());

        characters.MapPut("/{id:int}/avatar", async (int id, Stream body, CharacterService service, CancellationToken ct) =>
            (await service.SetAvatarAsync(id, await ReadAsync(body, ct))).ToHttp());

        characters.MapGet("/{id:int}/avatar", async (int id, CharacterService service, CancellationToken ct) =>
            await service.GetAvatarAsync(id, ct) switch
            {
                CharacterAvatar avatar => Results.Bytes(avatar.Data, avatar.ContentType),
                Error error => ((Result)error).ToHttp(),
            });
    }

    private static async Task<byte[]> ReadAsync(Stream body, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await body.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }
}
