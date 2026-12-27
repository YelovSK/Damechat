using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Damechat.Server.Features.Replies;

/// <summary>One event of the reply stream. The text is what was added since the last event for this message.</summary>
public sealed record ReplyEvent(int MessageId, string Content = "", string Reasoning = "");

public sealed class ReplyStream(ReplyRunner runner)
{
    public const string TextEvent = "text";
    public const string EndEvent = "end";

    /// <summary>
    /// Merges several replies into one stream, because browsers only allow a handful of connections per server.
    /// Each reply starts with everything written so far and ends with an end event, once the message is saved.
    /// </summary>
    public async IAsyncEnumerable<SseItem<ReplyEvent>> ReadAsync(int[] messageIds, [EnumeratorCancellation] CancellationToken ct)
    {
        // Barely buffered, so that text piles up in the replies, where it merges into bigger events.
        var events = Channel.CreateBounded<SseItem<ReplyEvent>>(1);
        var forwarding = Task.WhenAll(messageIds.Select(id => ForwardAsync(id, events.Writer, ct)));
        _ = forwarding.ContinueWith(task => events.Writer.Complete(task.Exception?.InnerException), TaskScheduler.Default);

        await foreach (var item in events.Reader.ReadAllAsync(ct))
            yield return item;
    }

    private async Task ForwardAsync(int messageId, ChannelWriter<SseItem<ReplyEvent>> events, CancellationToken ct)
    {
        if (runner.Find(messageId) is { } reply)
        {
            await foreach (var text in reply.ReadAsync(ct))
                await events.WriteAsync(new(new ReplyEvent(messageId, text.Content, text.Reasoning), TextEvent), ct);
        }

        await events.WriteAsync(new(new ReplyEvent(messageId), EndEvent), ct);
    }
}
