using System.Diagnostics;
using Damechat.Core.Chats;
using Damechat.Server.Completions;
using Damechat.Server.Data;
using Damechat.Server.Features.Summaries;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Replies;

/// <summary>Writes one reply from start to finish and saves how it went.</summary>
public sealed class ReplyWriter(
    DamechatDbContext db,
    ConversationReader conversations,
    MeteredCompletions completions,
    SummaryQueue summaries,
    ILogger<ReplyWriter> logger)
{
    public async Task WriteAsync(LiveReply reply)
    {
        var message = await db.Messages.SingleAsync(m => m.Id == reply.MessageId);
        var generation = message.Generation!;
        try
        {
            await StreamAsync(reply, message);
            message.Status = MessageStatus.Complete;
            if (string.IsNullOrWhiteSpace(reply.Text.Content))
                Fail(message, "The model returned an empty reply.");
        }
        catch (OperationCanceledException) when (reply.Stopping.IsCancellationRequested)
        {
            message.Status = MessageStatus.Stopped;
        }
        catch (CompletionException exception)
        {
            Fail(message, exception.Message);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Reply {MessageId} failed", reply.MessageId);
            Fail(message, "Something went wrong on the server. The log has the details.");
        }

        var text = reply.Text;
        message.Content = text.Content.Trim();
        generation.Reasoning = text.Reasoning.Length > 0 ? text.Reasoning.Trim() : null;
        await db.SaveChangesAsync();

        if (message.Status == MessageStatus.Complete)
            summaries.Enqueue(new SummaryRequest(message.ChatId, message.Id, reply.ProfileId));
    }

    private async Task StreamAsync(LiveReply reply, Message message)
    {
        var profile = await db.ModelProfiles.AsNoTracking().Include(p => p.Connection).SingleAsync(p => p.Id == reply.ProfileId, reply.Stopping);
        var conversation = await conversations.ReadAsync(message.ChatId, message.ParentId, reply.Stopping);

        var prompt = conversation.BuildPrompt(profile);

        var generation = message.Generation!;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await foreach (var chunk in completions.StreamAsync(profile, prompt.Messages, reply.Stopping))
            {
                if (chunk.Content.Length > 0 || chunk.Reasoning.Length > 0)
                {
                    generation.FirstTokenMs ??= (int)stopwatch.ElapsedMilliseconds;
                    reply.Append(chunk.Content, chunk.Reasoning);
                }

                generation.FinishReason = chunk.FinishReason ?? generation.FinishReason;
                generation.Provider = chunk.Provider ?? generation.Provider;
                if (chunk.Usage is { } usage)
                {
                    generation.PromptTokens = usage.PromptTokens;
                    generation.CachedTokens = usage.CachedTokens;
                    generation.CompletionTokens = usage.CompletionTokens;
                    generation.ReasoningTokens = usage.ReasoningTokens;
                    generation.Cost = usage.Cost;
                }
            }
        }
        finally
        {
            generation.TotalMs = (int)stopwatch.ElapsedMilliseconds;
        }
    }

    private static void Fail(Message message, string error)
    {
        message.Status = MessageStatus.Failed;
        message.Generation!.Error = error;
    }
}
