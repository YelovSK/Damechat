using System.ComponentModel.DataAnnotations;
using Damechat.Core.Personas;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Http;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Personas;

public sealed record PersonaInput([Required] string Name, string Description = "");

public static class PersonaEndpoints
{
    public static void MapPersonas(this IEndpointRouteBuilder api)
    {
        var personas = api.MapGroup("/personas");

        personas.MapGet("/", (DamechatDbContext db, CancellationToken ct) =>
            db.Personas.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct));

        personas.MapPost("/", async (PersonaInput input, DamechatDbContext db) =>
        {
            var persona = new Persona { Name = input.Name, Description = input.Description };
            db.Personas.Add(persona);
            await db.SaveChangesAsync();
            return persona;
        });

        personas.MapPut("/{id:int}", async (int id, PersonaInput input, DamechatDbContext db) =>
        {
            if (await db.Personas.FindAsync(id) is not { } persona)
                return NotFound.ToHttp();

            persona.Name = input.Name;
            persona.Description = input.Description;
            await db.SaveChangesAsync();
            return Results.Ok(persona);
        });

        personas.MapDelete("/{id:int}", async (int id, DamechatDbContext db) =>
            await db.Personas.Where(p => p.Id == id).ExecuteDeleteAsync() > 0 ? Results.NoContent() : NotFound.ToHttp());
    }

    private static Result NotFound => Error.NotFound("Persona");
}
