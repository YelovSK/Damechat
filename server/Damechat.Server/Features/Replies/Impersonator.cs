using System.Runtime.CompilerServices;
using Damechat.Core.Chats;
using Damechat.Core.Connections;
using Damechat.Core.Prompts;
using Damechat.Core.Results;
using Damechat.Server.Completions;
using Damechat.Server.Data;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Replies;

/// <summary>Either the next piece of the message, or why there won't be any more.</summary>
public sealed record ImpersonationEvent(string Text = "", string? Error = null);

/// <summary>Writes the user's next message for them. Nothing is saved, so it only runs while someone is listening.</summary>
public sealed class Impersonator(DamechatDatabase db, ConversationReader conversations, ProfilePicker picker, MeteredCompletions completions)
{
    public async Task<Result<IAsyncEnumerable<ImpersonationEvent>>> StartAsync(int branchId, ImpersonationInput input, CancellationToken ct)
    {
        if (await db.Branches.SingleOrDefaultAsync(b => b.Id == branchId, ct) is not { } branch)
            return Error.NotFound("Branch");

        if (branch.HeadMessageId is { } head && await db.Messages.AnyAsync(m => m.Id == head && m.Status == MessageStatus.Generating, ct))
            return Error.Conflict("The latest reply is still being written.");

        if (!(await picker.FindAsync(input.ModelProfileId is { } id ? [id] : [])).IsSuccess(out var profiles, out var error))
            return error;

        var profile = profiles[0];
        profile.Connection = await db.Connections.SingleAsync(c => c.Id == profile.ConnectionId, ct);
        var conversation = await conversations.ReadAsync(branch.ChatId, branch.HeadMessageId, ct);
        return new(WriteAsync(profile, conversation.BuildImpersonationPrompt(profile, input.Directions), ct));
    }

    private async IAsyncEnumerable<ImpersonationEvent> WriteAsync(ModelProfile profile, Prompt prompt, [EnumeratorCancellation] CancellationToken ct)
    {
        await using var chunks = completions.StreamAsync(profile, prompt.Messages, ct).GetAsyncEnumerator(ct);
        var isEmpty = true;
        while (true)
        {
            string? error = null;
            try
            {
                if (!await chunks.MoveNextAsync())
                    break;
            }
            catch (CompletionException exception)
            {
                error = exception.Message;
            }

            if (error is not null)
            {
                yield return new ImpersonationEvent(Error: error);
                yield break;
            }

            if (chunks.Current.Content is { Length: > 0 } text)
            {
                isEmpty &= string.IsNullOrWhiteSpace(text);
                yield return new ImpersonationEvent(text);
            }
        }

        if (isEmpty)
            yield return new ImpersonationEvent(Error: "The model returned an empty message.");
    }
}
