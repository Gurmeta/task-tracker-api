using System.Threading.Channels;
using TaskTracker.Api.Models;

namespace TaskTracker.Api.Webhooks;

public record WebhookNotification(string Event, TaskItem Task);

// Hands task changes to the background sender, so requests never wait for a receiver.
// The queue is in memory and bounded: delivery is attempted at most once.
public sealed class WebhookQueue(ILogger<WebhookQueue> logger)
{
    private readonly Channel<WebhookNotification> _channel =
        Channel.CreateBounded<WebhookNotification>(new BoundedChannelOptions(1000) { SingleReader = true });

    public ChannelReader<WebhookNotification> Reader => _channel.Reader;

    public void Publish(WebhookNotification notification)
    {
        if (!_channel.Writer.TryWrite(notification))
        {
            logger.LogWarning("The webhook queue is full; {Event} of task {TaskId} is dropped.",
                notification.Event, notification.Task.Id);
        }
    }
}
