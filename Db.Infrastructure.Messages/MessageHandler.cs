using Message.Interfaces;
using Microsoft.Extensions.Logging;
namespace Db.Infrastructure.Messages;

internal abstract class MessageHandler<T, TEvent, TMessageSender>(TMessageSender messageSender) : IEventHandler<T, TEvent>, IDisposable
     where TEvent : class, IEvent<T>
    where TMessageSender:IMessageSender
{
    private const int SemaphoreMaxCount = 1;

    private readonly SemaphoreSlim _connectionLock = new(1, SemaphoreMaxCount);

    protected TMessageSender MessageSender { get; private set; } = messageSender;

    protected async Task ProcessSendMessageAsync(TEvent @event, ILogger logger, CancellationToken cancellationToken)
    {
        try
        {
            if (!MessageSender.IsConnected)
            {
                await _connectionLock.WaitAsync(cancellationToken);

                try
                {
                    if (!MessageSender.IsConnected)
                    {
                        await MessageSender.Start(cancellationToken);
                    }
                }
                finally
                {
                    ReleaseSemaphoreIfNeed(_connectionLock);
                }
            }

            await SendMessageAsync(@event, cancellationToken);

            LogNotificationInfo(logger, @event.EventName);
        }
        catch (Exception ex)
        {
            LogNotificationError(logger, @event.EventName, ex);
        }
    }

    protected abstract Task SendMessageAsync(TEvent @event, CancellationToken cancellationToken);

    private static void LogNotificationError(ILogger logger, string notificationName, Exception ex) =>
        logger.LogError(ex, "Error publishing notification: {NotificationName}", notificationName);

    private static void LogNotificationInfo(ILogger logger, string notificationName)
    {
        logger.LogInformation("Successfully published notification: {NotificationName}", notificationName);
    }

    private static void ReleaseSemaphoreIfNeed(SemaphoreSlim semaphoreSlim)
    {
        if (semaphoreSlim.CurrentCount < SemaphoreMaxCount)
            semaphoreSlim.Release();
    }

    protected virtual void Dispose()
    {
        ReleaseSemaphoreIfNeed(_connectionLock);
        _connectionLock.Dispose();
    }

    public abstract Task Handle(TEvent notification, CancellationToken cancellationToken);

    void IDisposable.Dispose()
    {
        Dispose();
    }
}