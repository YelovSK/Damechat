using System.Collections.Concurrent;

namespace Damechat.Server.Features.Replies;

/// <summary>Writes replies in the background, so they don't depend on anyone being connected.</summary>
public sealed class ReplyRunner(IServiceScopeFactory scopes, ILogger<ReplyRunner> logger) : IHostedService
{
    private readonly ConcurrentDictionary<int, (LiveReply Reply, Task Task)> _running = new();

    public void Start(int messageId, int profileId)
    {
        var reply = new LiveReply(messageId, profileId);
        var task = new Task<Task>(() => RunAsync(reply));
        _running[messageId] = (reply, task.Unwrap());
        task.Start(TaskScheduler.Default);
    }

    /// <summary>The reply if it is still being written.</summary>
    public LiveReply? Find(int messageId) => _running.TryGetValue(messageId, out var entry) ? entry.Reply : null;

    /// <summary>Stops those of the messages that are being written and waits until what they have is saved.</summary>
    public async Task StopAsync(IEnumerable<int> messageIds)
    {
        var tasks = new List<Task>();
        foreach (var id in messageIds)
        {
            if (!_running.TryGetValue(id, out var entry))
                continue;

            entry.Reply.Stop();
            tasks.Add(entry.Task);
        }

        await Task.WhenAll(tasks);
    }

    Task IHostedService.StartAsync(CancellationToken ct) => Task.CompletedTask;

    Task IHostedService.StopAsync(CancellationToken ct) => StopAsync(_running.Keys).WaitAsync(ct);

    private async Task RunAsync(LiveReply reply)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ReplyWriter>().WriteAsync(reply);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Reply {MessageId} could not be saved", reply.MessageId);
        }
        finally
        {
            // In this order, whoever sees the reply finish finds the saved message.
            _running.TryRemove(reply.MessageId, out _);
            reply.Finish();
        }
    }
}
