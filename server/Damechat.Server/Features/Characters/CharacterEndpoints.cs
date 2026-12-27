using Damechat.Server.Data;
using Damechat.Server.Http;
using Microsoft.EntityFrameworkCore;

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
            (await service.ImportAsync(await body.ReadFileAsync(ct))).ToHttp());

        characters.MapPut("/{id:int}/avatar", async (int id, Stream body, CharacterService service, CancellationToken ct) =>
            (await service.SetAvatarAsync(id, await body.ReadFileAsync(ct))).ToHttp());

        characters.MapGet("/{id:int}/avatar", (int id, HttpContext context, AvatarFiles files, DamechatDbContext db, CancellationToken ct) =>
            context.SendAvatarAsync(files, db.CharacterAvatars.Where(a => a.CharacterId == id).Select(a => a.FileName).SingleOrDefaultAsync(ct)));

        characters.MapGet("/{id:int}/thumbnail", (int id, int? width, int? height, HttpContext context, DamechatDbContext db, CancellationToken ct) =>
            context.SendThumbnailAsync(width, height, db.CharacterAvatars.Where(a => a.CharacterId == id).Select(a => a.Thumbnail).SingleOrDefaultAsync(ct)));
    }
}
