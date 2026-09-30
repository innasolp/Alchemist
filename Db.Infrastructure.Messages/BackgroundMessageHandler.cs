using BackgroundTaskQueue;
using Message.Interfaces;
using Microsoft.Extensions.Logging;

namespace Db.Infrastructure.Messages;

internal class BackgroundMessageHandler<T, TEvent>(IMessageSender messageSender, IBackgroundTaskQueue backgroundTaskQueue)
    : IEventHandler<T, TEvent>, IDisposable
    where TEvent: class, IEvent<T>
{
    private readonly IMessageSender _messageSender = messageSender;

    private readonly IBackgroundTaskQueue _backgroundTaskQueue = backgroundTaskQueue;

    private const int SemaphoreMaxCount = 1;

    private readonly SemaphoreSlim _connectionLock = new(1, SemaphoreMaxCount);

    private async Task SendMessageAsync(T @event, string eventName, ILogger logger, CancellationToken cancellationToken)
    {
        try
        {
            if (!_messageSender.IsConnected)
            {
                await _connectionLock.WaitAsync(cancellationToken);

                try
                {
                    if (!_messageSender.IsConnected)
                    {
                        await _messageSender.Start(cancellationToken);
                    }
                }
                finally
                {
                    ReleaseSemaphoreIfNeed(_connectionLock);
                }
            }

            await _messageSender.Send(@event, eventName, cancellationToken);

            LogNotificationInfo(logger, eventName);
        }
        catch (Exception ex)
        {
            LogNotificationError(logger, eventName, ex);
        }
    }

    private static void LogNotificationError(ILogger logger, string notificationName, Exception ex) => 
        logger.LogError(ex, "Error publishing notification: {NotificationName}", notificationName);

    private static void LogNotificationInfo(ILogger logger, string notificationName)
    {
        logger.LogInformation("Successfully published notification: {NotificationName}", notificationName);
    }

    public async Task Handle(TEvent notification, CancellationToken cancellationToken)
    {
        await _backgroundTaskQueue.QueueBackgroundWorkItemAsync((token, logger) =>
           new ValueTask(SendMessageAsync(notification.Entity, notification.EventName, logger, token)), cancellationToken);
    }

    private static void ReleaseSemaphoreIfNeed(SemaphoreSlim semaphoreSlim)
    {
        if (semaphoreSlim.CurrentCount < SemaphoreMaxCount)
            semaphoreSlim.Release();
    }

    public void Dispose()
    {
        ReleaseSemaphoreIfNeed(_connectionLock);
        _connectionLock.Dispose();
    }
}