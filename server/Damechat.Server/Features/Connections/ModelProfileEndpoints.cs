using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Damechat.Core.Connections;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Damechat.Server.Http;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Connections;

public sealed record ModelProfileInput(
    [Required] string Name,
    int ConnectionId,
    [Required] string Model,
    [Range(1_000, int.MaxValue)] int ContextTokens = 32_000,
    [Range(1, int.MaxValue)] int? MaxOutputTokens = null,
    double? Temperature = null,
    double? TopP = null,
    JsonElement? ExtraBody = null);

public sealed record ModelProfileDto(
    int Id,
    string Name,
    int ConnectionId,
    string Model,
    int ContextTokens,
    int? MaxOutputTokens,
    double? Temperature,
    double? TopP,
    JsonElement? ExtraBody,
    bool IsDefault);

public static class ModelProfileEndpoints
{
    public static void MapModelProfiles(this IEndpointRouteBuilder api)
    {
        var profiles = api.MapGroup("/model-profiles");

        profiles.MapGet("/", async (DamechatDatabase db, CancellationToken ct) =>
        {
            var defaultId = await GetDefaultIdAsync(db);
            var all = await db.ModelProfiles.OrderBy(p => p.Name).ToListAsync(ct);
            return all.ConvertAll(profile => ToDto(profile, defaultId));
        });

        profiles.MapPost("/", async (ModelProfileInput input, DamechatDatabase db) =>
        {
            if (!ToProfile(input).IsSuccess(out var profile, out var error))
                return error.ToHttp();

            await using var transaction = await db.BeginTransactionAsync();
            var isFirst = !await db.ModelProfiles.AnyAsync();
            await db.ModelProfiles.AddAsync(profile);
            if (isFirst)
                await MakeDefaultAsync(db, profile.Id);

            await transaction.CommitAsync();
            return Results.Ok(ToDto(profile, await GetDefaultIdAsync(db)));
        });

        profiles.MapPut("/{id:int}", async (int id, ModelProfileInput input, DamechatDatabase db) =>
        {
            if (!ToProfile(input, id).IsSuccess(out var profile, out var error))
                return error.ToHttp();

            return await db.ModelProfiles.UpdateAsync(profile) > 0
                ? Results.Ok(ToDto(profile, await GetDefaultIdAsync(db)))
                : NotFound.ToHttp();
        });

        profiles.MapPut("/{id:int}/default", async (int id, DamechatDatabase db) =>
        {
            await MakeDefaultAsync(db, id);
            return Results.NoContent();
        });

        profiles.MapDelete("/{id:int}", async (int id, DamechatDatabase db) =>
            await db.ModelProfiles.Where(p => p.Id == id).ExecuteDeleteAsync() > 0 ? Results.NoContent() : NotFound.ToHttp());
    }

    private static Result NotFound => Error.NotFound("Model profile");

    private static Result<ModelProfile> ToProfile(ModelProfileInput input, int id = 0)
    {
        if (input.ExtraBody is { ValueKind: not JsonValueKind.Object })
            return Error.Invalid("The extra body has to be a JSON object.");

        var profile = new ModelProfile
        {
            Id = id,
            Name = input.Name,
            ConnectionId = input.ConnectionId,
            Model = input.Model,
            ContextTokens = input.ContextTokens,
            MaxOutputTokens = input.MaxOutputTokens,
            Temperature = input.Temperature,
            TopP = input.TopP,
            ExtraBody = input.ExtraBody?.GetRawText(),
        };

        return profile.PromptTokenBudget > 0
            ? profile
            : Error.Invalid("The reply would take up the whole context. Raise the context size or lower the output limit.");
    }

    private static Task MakeDefaultAsync(DamechatDatabase db, int id)
        => db.Settings.ExecuteUpdateAsync(set => set.Set(s => s.DefaultModelProfileId, id));

    private static Task<int?> GetDefaultIdAsync(DamechatDatabase db)
        => db.Settings.Select(s => s.DefaultModelProfileId).SingleAsync();

    private static ModelProfileDto ToDto(ModelProfile profile, int? defaultId) => new(
        profile.Id,
        profile.Name,
        profile.ConnectionId,
        profile.Model,
        profile.ContextTokens,
        profile.MaxOutputTokens,
        profile.Temperature,
        profile.TopP,
        profile.ExtraBody is null ? null : JsonElement.Parse(profile.ExtraBody),
        profile.Id == defaultId);
}
