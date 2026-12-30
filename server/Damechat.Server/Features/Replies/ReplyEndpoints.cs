using System.ComponentModel.DataAnnotations;
using Damechat.Server.Http;

namespace Damechat.Server.Features.Replies;

/// <param name="ModelProfileIds">One reply is written per entry, all at once. Empty means the default profile.</param>
/// <param name="After">The latest reply, or the alternate of it to go on from. Null for the one the branch is on.</param>
public sealed record SendInput([Required] string Content, List<int> ModelProfileIds, int? After = null);

/// <param name="ModelProfileIds">See <see cref="SendInput"/>.</param>
public sealed record ReplyInput(List<int> ModelProfileIds);

/// <param name="Directions">What the user wants from the message. May be empty.</param>
/// <param name="ModelProfileId">Null for the default profile.</param>
public sealed record ImpersonationInput(string Directions = "", int? ModelProfileId = null);

public sealed record StartedReplies(List<int> MessageIds);

public static class ReplyEndpoints
{
    public static void MapReplies(this IEndpointRouteBuilder api)
    {
        var branches = api.MapGroup("/branches/{id:int}");
        branches.MapPost("/messages", (int id, SendInput input, ReplyService service) => service.SendAsync(id, input).ToHttp());
        branches.MapPost("/replies", (int id, ReplyInput input, ReplyService service) => service.ReplyAsync(id, input).ToHttp());
        branches.MapPost("/impersonation", (int id, ImpersonationInput input, Impersonator impersonator, CancellationToken ct) =>
            impersonator.StartAsync(id, input, ct).ToHttp(events => TypedResults.ServerSentEvents(events)));
        branches.MapGet("/prompt", (int id, int? modelProfileId, ReplyService service, CancellationToken ct) =>
            service.PreviewPromptAsync(id, modelProfileId, ct).ToHttp());

        var replies = api.MapGroup("/replies");
        replies.MapPost("/{id:int}/stop", (int id, ReplyService service) => service.StopAsync(id).ToHttp());
        replies.MapGet("/stream", (int[] id, ReplyStream stream, CancellationToken ct) =>
            TypedResults.ServerSentEvents(stream.ReadAsync(id, ct)));
    }
}
