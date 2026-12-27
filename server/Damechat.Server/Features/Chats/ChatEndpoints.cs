using Damechat.Server.Http;
using Microsoft.AspNetCore.Mvc;

namespace Damechat.Server.Features.Chats;

public static class ChatEndpoints
{
    private const long MaxImportBytes = 128 * 1024 * 1024;

    public static void MapChats(this IEndpointRouteBuilder api)
    {
        var chats = api.MapGroup("/chats");
        chats.MapGet("/", (ChatService service, CancellationToken ct) => service.ListAsync(ct));
        chats.MapGet("/{id:int}", (int id, ChatService service, CancellationToken ct) => service.GetAsync(id, ct).ToHttp());
        chats.MapPost("/", (CreateChatInput input, ChatService service) => service.CreateAsync(input).ToHttp());
        chats.MapPut("/{id:int}/name", (int id, RenameInput input, ChatService service) => service.RenameAsync(id, input.Name).ToHttp());
        chats.MapPut("/{id:int}/persona", (int id, SetPersonaInput input, ChatService service) => service.SetPersonaAsync(id, input.PersonaId).ToHttp());
        chats.MapDelete("/{id:int}", (int id, ChatService service) => service.DeleteAsync(id).ToHttp());
        chats.MapPost("/{id:int}/branches", (int id, CreateBranchInput input, BranchService service) => service.CreateAsync(id, input).ToHttp());

        // All files in one request, because the branches of a chat are spread over several.
        api.MapPost("/characters/{id:int}/chats/import", (int id, IFormFileCollection files, ChatImportService service, CancellationToken ct) =>
                service.ImportAsync(id, files, ct).ToHttp())
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(MaxImportBytes));

        var branches = api.MapGroup("/branches");
        branches.MapGet("/{id:int}/messages", (int id, BranchService service, CancellationToken ct) => service.GetHistoryAsync(id, ct).ToHttp());
        branches.MapPut("/{id:int}/name", (int id, RenameInput input, BranchService service) => service.RenameAsync(id, input.Name).ToHttp());
        branches.MapPut("/{id:int}/head", (int id, SwipeInput input, BranchService service) => service.SwipeAsync(id, input.MessageId).ToHttp());
        branches.MapDelete("/{id:int}", (int id, BranchService service) => service.DeleteAsync(id).ToHttp());
        branches.MapDelete("/{id:int}/messages/{messageId:int}", (int id, int messageId, BranchService service) =>
            service.DeleteMessageAsync(id, messageId).ToHttp());

        api.MapPut("/messages/{id:int}", (int id, EditInput input, MessageService service) => service.EditAsync(id, input.Content).ToHttp());
        api.MapPut("/summaries/{id:int}", (int id, EditInput input, MessageService service) => service.EditSummaryAsync(id, input.Content).ToHttp());
        api.MapDelete("/summaries/{id:int}", (int id, MessageService service) => service.DeleteSummaryAsync(id).ToHttp());
    }
}
