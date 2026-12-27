using System.Threading.Channels;

namespace Damechat.Server.Features.Summaries;

/// <summary>Asks for a look at whether the history up to a message has outgrown its summary.</summary>
public sealed record SummaryRequest(int ChatId, int MessageId, int ProfileId);

public sealed class SummaryQueue
{
    private readonly Channel<SummaryRequest> _requests = Channel.CreateUnbounded<SummaryRequest>();

    public void Enqueue(SummaryRequest request) => _requests.Writer.TryWrite(request);

    public IAsyncEnumerable<SummaryRequest> ReadAllAsync(CancellationToken ct) => _requests.Reader.ReadAllAsync(ct);
}
