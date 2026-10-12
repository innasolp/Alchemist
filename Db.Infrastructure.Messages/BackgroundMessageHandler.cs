using BackgroundTaskQueue;
using Message.Interfaces;

namespace Db.Infrastructure.Messages;

internal class BackgroundMessageHandler<T, TEvent>(IMessageSender messageSender, IBackgroundTaskQueue backgroundTaskQueue)
    : MessageHandler<T, TEvent, IMessageSender>(messageSender)
    where TEvent: class, IEvent<T>
{
    private readonly IBackgroundTaskQueue _backgroundTaskQueue = backgroundTaskQueue;

    public override async Task Handle(TEvent notification, CancellationToken cancellationToken)
    {
        await _backgroundTaskQueue.QueueBackgroundWorkItemAsync((token, logger) =>
           new ValueTask(ProcessSendMessageAsync(notification, logger, token)), cancellationToken);
    }

    protected override Task SendMessageAsync(TEvent @event, CancellationToken cancellationToken)
    {
        return MessageSender.Send(@event.Entity, @event.EventName, cancellationToken);
    }
}