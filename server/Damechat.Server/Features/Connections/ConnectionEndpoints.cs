using System.ComponentModel.DataAnnotations;
using Damechat.Core.Connections;
using Damechat.Core.Results;
using Damechat.Server.Completions;
using Damechat.Server.Data;
using Damechat.Server.Http;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Connections;

/// <param name="ApiKey">Null keeps the stored key.</param>
public sealed record ConnectionInput([Required] string Name, [Required, Url] string BaseUrl, string? ApiKey = null);

public sealed record ConnectionDto(int Id, string Name, string BaseUrl, bool HasApiKey);

public static class ConnectionEndpoints
{
    public static void MapConnections(this IEndpointRouteBuilder api)
    {
        var connections = api.MapGroup("/connections");

        connections.MapGet("/", (DamechatDatabase db, CancellationToken ct) =>
            db.Connections
                .OrderBy(c => c.Name)
                .Select(c => new ConnectionDto(c.Id, c.Name, c.BaseUrl, c.ApiKey != ""))
                .ToListAsync(ct));

        connections.MapPost("/", async (ConnectionInput input, DamechatDatabase db) =>
        {
            var connection = new Connection { Name = input.Name, BaseUrl = input.BaseUrl, ApiKey = input.ApiKey ?? "" };
            await db.Connections.AddAsync(connection);
            return ToDto(connection);
        });

        connections.MapPut("/{id:int}", async (int id, ConnectionInput input, DamechatDatabase db) =>
        {
            if (await db.Connections.SingleOrDefaultAsync(c => c.Id == id) is not { } connection)
                return NotFound.ToHttp();

            connection.Name = input.Name;
            connection.BaseUrl = input.BaseUrl;
            connection.ApiKey = input.ApiKey ?? connection.ApiKey;
            await db.Connections.UpdateAsync(connection);
            return Results.Ok(ToDto(connection));
        });

        connections.MapDelete("/{id:int}", async (int id, DamechatDatabase db) =>
            await db.Connections.Where(c => c.Id == id).ExecuteDeleteAsync() > 0 ? Results.NoContent() : NotFound.ToHttp());

        connections.MapGet("/{id:int}/models", async (int id, DamechatDatabase db, ICompletionClient client, CancellationToken ct) =>
            await db.Connections.SingleOrDefaultAsync(c => c.Id == id, ct) is { } connection
                ? (await client.ListModelsAsync(connection, ct)).ToHttp()
                : NotFound.ToHttp());
    }

    private static Result NotFound => Error.NotFound("Connection");

    private static ConnectionDto ToDto(Connection connection)
        => new(connection.Id, connection.Name, connection.BaseUrl, connection.ApiKey.Length > 0);
}
