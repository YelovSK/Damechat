using System.Runtime.CompilerServices;
using System.Text;

namespace Damechat.Server.Features.Replies;

public readonly record struct ReplyText(string Content, string Reasoning);

/// <summary>
/// A reply while it is being written. Any number of readers can follow along, starting at any time.
/// Each reads at its own pace: a slow one gets bigger pieces instead of falling behind.
/// </summary>
public sealed class LiveReply(int messageId, int profileId)
{
    private readonly Lock _lock = new();
    private readonly StringBuilder _content = new();
    private readonly StringBuilder _reasoning = new();
    private readonly CancellationTokenSource _stop = new();
    private TaskCompletionSource _changed = NewSignal();
    private bool _finished;

    public int MessageId { get; } = messageId;
    public int ProfileId { get; } = profileId;

    /// <summary>Cancelled when the reply should stop early.</summary>
    public CancellationToken Stopping => _stop.Token;

    public void Stop() => _stop.Cancel();

    public ReplyText Text
    {
        get
        {
            lock (_lock)
                return new ReplyText(_content.ToString(), _reasoning.ToString());
        }
    }

    public void Append(string content, string reasoning)
    {
        lock (_lock)
        {
            _content.Append(content);
            _reasoning.Append(reasoning);
            SignalChange();
        }
    }

    public void Finish()
    {
        lock (_lock)
        {
            _finished = true;
            SignalChange();
        }
    }

    /// <summary>Everything written so far, then each addition until the reply is finished.</summary>
    public async IAsyncEnumerable<ReplyText> ReadAsync([EnumeratorCancellation] CancellationToken ct)
    {
        int contentRead = 0, reasoningRead = 0;
        while (true)
        {
            ReplyText added;
            Task changed;
            bool finished;
            lock (_lock)
            {
                added = new ReplyText(
                    _content.ToString(contentRead, _content.Length - contentRead),
                    _reasoning.ToString(reasoningRead, _reasoning.Length - reasoningRead));
                contentRead = _content.Length;
                reasoningRead = _reasoning.Length;
                changed = _changed.Task;
                finished = _finished;
            }

            if (added.Content.Length > 0 || added.Reasoning.Length > 0)
                yield return added;

            if (finished)
                yield break;

            await changed.WaitAsync(ct);
        }
    }

    private void SignalChange()
    {
        _changed.SetResult();
        _changed = NewSignal();
    }

    // Without this, readers would run inside the lock, on the writer's time.
    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
