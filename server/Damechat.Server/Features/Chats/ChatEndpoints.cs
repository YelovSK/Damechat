using Damechat.Server.Features.Replies;
using Damechat.Server.Http;

namespace Damechat.Server.Features.Chats;

public static class ChatEndpoints
{
    public static void MapChats(this IEndpointRouteBuilder api)
    {
        var chats = api.MapGroup("/chats");
        chats.MapGet("/", (ChatService service, CancellationToken ct) => service.ListAsync(ct));
        chats.MapGet("/{id:int}", (int id, ChatService service, CancellationToken ct) => service.GetAsync(id, ct).ToHttp());
        chats.MapGet("/{id:int}/open", (int id, int? branchId, ChatService service, CancellationToken ct) => service.OpenAsync(id, branchId, ct).ToHttp());
        chats.MapPost("/", (StartChatInput input, ReplyService service) => service.StartChatAsync(input).ToHttp());
        api.MapGet("/characters/{id:int}/new-chat", (int id, int? personaId, ChatService service, CancellationToken ct) =>
            service.GetNewAsync(id, personaId, ct).ToHttp());
        chats.MapPut("/{id:int}/name", (int id, RenameInput input, ChatService service) => service.RenameAsync(id, input.Name).ToHttp());
        chats.MapPut("/{id:int}/persona", (int id, SetPersonaInput input, ChatService service) => service.SetPersonaAsync(id, input.PersonaId).ToHttp());
        chats.MapPut("/{id:int}/preset", (int id, SetPresetInput input, ChatService service) => service.SetPresetAsync(id, input.PresetId).ToHttp());
        chats.MapDelete("/{id:int}", (int id, ChatService service) => service.DeleteAsync(id).ToHttp());
        chats.MapPost("/{id:int}/branches", (int id, CreateBranchInput input, BranchService service) => service.CreateAsync(id, input).ToHttp());

        var branches = api.MapGroup("/branches");
        branches.MapGet("/{id:int}/messages", (int id, int? after, BranchService service, CancellationToken ct) =>
            service.GetHistoryAsync(id, after, ct).ToHttp());
        branches.MapPut("/{id:int}/name", (int id, RenameInput input, BranchService service) => service.RenameAsync(id, input.Name).ToHttp());
        branches.MapPut("/{id:int}/head", (int id, SwipeInput input, BranchService service) => service.SwipeAsync(id, input.MessageId).ToHttp());
        branches.MapDelete("/{id:int}", (int id, BranchService service) => service.DeleteAsync(id).ToHttp());
        branches.MapDelete("/{id:int}/messages/{messageId:int}", (int id, int messageId, BranchService service) =>
            service.DeleteMessageAsync(id, messageId).ToHttp());

        api.MapGet("/messages/{id:int}/alternates", (int id, MessageService service, CancellationToken ct) => service.GetAlternatesAsync(id, ct).ToHttp());
        api.MapGet("/messages/{id:int}/reasoning", (int id, MessageService service, CancellationToken ct) => service.GetReasoningAsync(id, ct).ToHttp());
        api.MapPut("/messages/{id:int}", (int id, EditInput input, MessageService service) => service.EditAsync(id, input.Content).ToHttp());
        api.MapPut("/summaries/{id:int}", (int id, EditInput input, MessageService service) => service.EditSummaryAsync(id, input.Content).ToHttp());
        api.MapDelete("/summaries/{id:int}", (int id, MessageService service) => service.DeleteSummaryAsync(id).ToHttp());
    }
}
