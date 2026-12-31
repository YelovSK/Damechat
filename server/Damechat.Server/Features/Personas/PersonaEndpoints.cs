using System.ComponentModel.DataAnnotations;
using Damechat.Core.Avatars;
using Damechat.Core.Personas;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Http;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Personas;

public sealed record PersonaInput([Required] string Name, string Description = "");

public sealed record PersonaDto(int Id, string Name, string Description, string? ThumbnailUrl, bool IsDefault);

public static class PersonaEndpoints
{
    public static void MapPersonas(this IEndpointRouteBuilder api)
    {
        var personas = api.MapGroup("/personas");

        personas.MapGet("/", (DamechatDatabase db, CancellationToken ct) => ReadAsync(db, db.Personas.OrderBy(p => p.Name), ct));

        personas.MapPost("/", async (PersonaInput input, DamechatDatabase db) =>
        {
            var persona = ToPersona(input);
            await db.Personas.AddAsync(persona);
            return await GetAsync(db, persona.Id);
        });

        personas.MapPut("/{id:int}", async (int id, PersonaInput input, DamechatDatabase db) =>
            await db.Personas.UpdateAsync(ToPersona(input, id)) > 0
                ? Results.Ok(await GetAsync(db, id))
                : NotFound.ToHttp());

        personas.MapPut("/{id:int}/default", async (int id, DamechatDatabase db) =>
        {
            await db.Settings.ExecuteUpdateAsync(set => set.Set(s => s.DefaultPersonaId, id));
            return Results.NoContent();
        });

        personas.MapDelete("/{id:int}/default", async (int id, DamechatDatabase db) =>
        {
            await db.Settings
                .Where(s => s.DefaultPersonaId == id)
                .ExecuteUpdateAsync(set => set.Set(s => s.DefaultPersonaId, (int?)null));
            return Results.NoContent();
        });

        personas.MapDelete("/{id:int}", async (int id, DamechatDatabase db, AvatarFiles avatarFiles) =>
        {
            var image = await FindImageAsync(db, id);
            if (await db.Personas.Where(p => p.Id == id).ExecuteDeleteAsync() == 0)
                return NotFound.ToHttp();

            avatarFiles.Delete(image);
            return Results.NoContent();
        });

        // The image is sent as the raw request body.
        personas.MapPut("/{id:int}/avatar", async (int id, Stream body, DamechatDatabase db, AvatarFiles avatarFiles, CancellationToken ct) =>
        {
            if (!await db.Personas.AnyAsync(p => p.Id == id, ct))
                return NotFound.ToHttp();

            var avatar = new PersonaAvatar { PersonaId = id };
            var result = avatarFiles.Replace(avatar, await body.ReadFileAsync(ct));
            if (result is Ok)
            {
                var oldImage = await FindImageAsync(db, id);
                await db.PersonaAvatars.UpsertAsync(avatar, conflict => conflict.OnConflict(a => a.PersonaId).DoUpdateAll());
                avatarFiles.Delete(oldImage);
            }

            return result.ToHttp();
        });

        personas.MapGet("/{id:int}/thumbnail", (int id, int? width, int? height, HttpContext context, DamechatDatabase db, CancellationToken ct) =>
            context.SendThumbnailAsync(width, height, db.PersonaAvatars.Where(a => a.PersonaId == id).Select(a => a.Thumbnail).SingleOrDefaultAsync(ct)));
    }

    private static Result NotFound => Error.NotFound("Persona");

    private static Persona ToPersona(PersonaInput input, int id = 0) => new() { Id = id, Name = input.Name, Description = input.Description };

    private static Task<string?> FindImageAsync(DamechatDatabase db, int id)
        => db.PersonaAvatars.Where(a => a.PersonaId == id).Select(a => a.FileName).SingleOrDefaultAsync();

    private static async Task<PersonaDto> GetAsync(DamechatDatabase db, int id)
        => (await ReadAsync(db, db.Personas.Where(p => p.Id == id))).Single();

    private static async Task<List<PersonaDto>> ReadAsync(DamechatDatabase db, IQueryable<Persona> personas, CancellationToken ct = default)
    {
        var rows = await (
            from persona in personas
            join avatar in db.PersonaAvatars on persona.Id equals avatar.PersonaId into avatars
            from avatar in avatars.DefaultIfEmpty()
            select new PersonaRow(
                persona.Id,
                persona.Name,
                persona.Description,
                avatar.FileName,
                db.Settings.Any(s => s.DefaultPersonaId == persona.Id))).ToListAsync(ct);

        return
        [
            .. rows.Select(row => new PersonaDto(
                row.Id,
                row.Name,
                row.Description,
                AvatarHttp.PersonaThumbnailUrl(row.Id, row.Image),
                row.IsDefault)),
        ];
    }
}

internal sealed record PersonaRow(int Id, string Name, string Description, string? Image, bool IsDefault);
