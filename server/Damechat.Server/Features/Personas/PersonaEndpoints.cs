using System.ComponentModel.DataAnnotations;
using Damechat.Core.Avatars;
using Damechat.Core.Personas;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Http;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Personas;

public sealed record PersonaInput([Required] string Name, string Description = "");

public sealed record PersonaDto(int Id, string Name, string Description, string? ThumbnailUrl, bool IsDefault);

public static class PersonaEndpoints
{
    public static void MapPersonas(this IEndpointRouteBuilder api)
    {
        var personas = api.MapGroup("/personas");

        personas.MapGet("/", (DamechatDbContext db, CancellationToken ct) => ToDtos(db, db.Personas.OrderBy(p => p.Name)).ToListAsync(ct));

        personas.MapPost("/", (PersonaInput input, DamechatDbContext db) =>
        {
            var persona = new Persona { Name = input.Name };
            db.Personas.Add(persona);
            return SaveAsync(db, persona, input);
        });

        personas.MapPut("/{id:int}", async (int id, PersonaInput input, DamechatDbContext db) =>
            await db.Personas.FindAsync(id) is { } persona
                ? Results.Ok(await SaveAsync(db, persona, input))
                : NotFound.ToHttp());

        personas.MapPut("/{id:int}/default", async (int id, DamechatDbContext db) =>
        {
            await db.Settings.ExecuteUpdateAsync(set => set.SetProperty(s => s.DefaultPersonaId, id));
            return Results.NoContent();
        });

        personas.MapDelete("/{id:int}/default", async (int id, DamechatDbContext db) =>
        {
            await db.Settings
                .Where(s => s.DefaultPersonaId == id)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.DefaultPersonaId, (int?)null));
            return Results.NoContent();
        });

        personas.MapDelete("/{id:int}", async (int id, DamechatDbContext db, AvatarFiles avatarFiles) =>
        {
            var image = await db.PersonaAvatars.Where(a => a.PersonaId == id).Select(a => a.FileName).SingleOrDefaultAsync();
            if (await db.Personas.Where(p => p.Id == id).ExecuteDeleteAsync() == 0)
                return NotFound.ToHttp();

            avatarFiles.Delete(image);
            return Results.NoContent();
        });

        // The image is sent as the raw request body.
        personas.MapPut("/{id:int}/avatar", async (int id, Stream body, DamechatDbContext db, AvatarFiles avatarFiles, CancellationToken ct) =>
        {
            if (await db.Personas.Include(p => p.Avatar).SingleOrDefaultAsync(p => p.Id == id, ct) is not { } persona)
                return NotFound.ToHttp();

            var oldImage = persona.Avatar?.FileName;
            persona.Avatar ??= new PersonaAvatar();
            var result = avatarFiles.Replace(persona.Avatar, await body.ReadFileAsync(ct));
            if (result is Ok)
            {
                await db.SaveChangesAsync(ct);
                avatarFiles.Delete(oldImage);
            }

            return result.ToHttp();
        });

        personas.MapGet("/{id:int}/thumbnail", (int id, int? width, int? height, HttpContext context, DamechatDbContext db, CancellationToken ct) =>
            context.SendThumbnailAsync(width, height, db.PersonaAvatars.Where(a => a.PersonaId == id).Select(a => a.Thumbnail).SingleOrDefaultAsync(ct)));
    }

    private static Result NotFound => Error.NotFound("Persona");

    private static async Task<PersonaDto> SaveAsync(DamechatDbContext db, Persona persona, PersonaInput input)
    {
        persona.Name = input.Name;
        persona.Description = input.Description;
        await db.SaveChangesAsync();
        return await ToDtos(db, db.Personas.Where(p => p.Id == persona.Id)).SingleAsync();
    }

    private static IQueryable<PersonaDto> ToDtos(DamechatDbContext db, IQueryable<Persona> personas)
        => personas.Select(p => new PersonaDto(
            p.Id,
            p.Name,
            p.Description,
            AvatarHttp.PersonaThumbnailUrl(p.Id, p.Avatar == null ? null : p.Avatar.FileName),
            db.Settings.Any(s => s.DefaultPersonaId == p.Id)));
}
