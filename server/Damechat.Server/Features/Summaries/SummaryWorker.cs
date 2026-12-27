using System.Text;
using Damechat.Core.Chats;
using Damechat.Core.Prompts;
using Damechat.Server.Completions;
using Damechat.Server.Data;
using Damechat.Server.Features.Replies;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Summaries;

/// <summary>
/// Summarizes one request at a time. Alternates all ask for the same summary, and this way
/// the second one already finds it done.
/// </summary>
public sealed class SummaryWorker(SummaryQueue queue, IServiceScopeFactory scopes, ILogger<SummaryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await foreach (var request in queue.ReadAllAsync(ct))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await SummarizeAsync(scope.ServiceProvider, request, ct);
            }
            catch (Exception exception) when (!ct.IsCancellationRequested)
            {
                // The next reply asks again.
                logger.LogWarning(exception, "Summarizing chat {ChatId} failed", request.ChatId);
            }
        }
    }

    private static async Task SummarizeAsync(IServiceProvider services, SummaryRequest request, CancellationToken ct)
    {
        var db = services.GetRequiredService<DamechatDbContext>();
        if (!await db.Messages.AnyAsync(m => m.Id == request.MessageId, ct))
            return;

        var conversation = await services.GetRequiredService<ConversationReader>().ReadAsync(request.ChatId, request.MessageId, ct);
        if (conversation.Settings.SummaryThresholdTokens is not { } threshold)
            return;

        var history = conversation.PromptHistory;
        var count = SummaryPlanner.CountToSummarize(history, threshold);
        if (count == 0)
            return;

        var prompt = SummaryPlanner.BuildPrompt(
            conversation.Settings.SummaryInstructions,
            conversation.Character.Name,
            conversation.Persona?.Name,
            conversation.Summary,
            history.Take(count));

        var profileId = conversation.Settings.SummaryModelProfileId ?? request.ProfileId;
        var profile = await db.ModelProfiles.AsNoTracking().Include(p => p.Connection).SingleAsync(p => p.Id == profileId, ct);

        var text = new StringBuilder();
        await foreach (var chunk in services.GetRequiredService<ICompletionClient>().StreamAsync(profile, prompt, ct))
            text.Append(chunk.Content);

        var content = text.ToString().Trim();
        if (content.Length == 0)
            throw new CompletionException("The model returned an empty summary.");

        db.Summaries.Add(new Summary { MessageId = conversation.History[count - 1].Id, Content = content });
        await db.SaveChangesAsync(ct);
    }
}
