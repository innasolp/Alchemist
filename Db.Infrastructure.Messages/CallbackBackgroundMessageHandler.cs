using BackgroundTaskQueue;
using Message.Interfaces;

namespace Db.Infrastructure.Messages;

internal class CallbackBackgroundMessageHandler<T, TEvent> 
    : MessageHandler<T, TEvent, IAcknowlegefulMessageSender>, ICallback<string>
    where TEvent : class, IIdentifiedEvent<T>
{
    private readonly IBackgroundTaskQueue _backgroundTaskQueue;

    public CallbackBackgroundMessageHandler(IAcknowlegefulMessageSender messageSender, IBackgroundTaskQueue backgroundTaskQueue)
        : base (messageSender)
    {
        _backgroundTaskQueue = backgroundTaskQueue;

        MessageSender.AcknowlegeCallbackAsync += AcknowlegeCallbackAsync;
    }

    private async Task AcknowlegeCallbackAsync(object sender, AcknowlegeEventArgs eventArgs)
    {
        var handlers = _callback;
        if (handlers == null)
            return;

        var args = new CallbackAsyncEventArgs<string>(eventArgs.RequestId);

        async Task HandlerTask(AsyncEventHandler<CallbackAsyncEventArgs<string>> handler)
        {
            await handler(this, args).ConfigureAwait(false);
        };

        var tasks = handlers.GetInvocationList()
            .OfType<AsyncEventHandler<CallbackAsyncEventArgs<string>>>()
            .Select(HandlerTask);

        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    event AsyncEventHandler<CallbackAsyncEventArgs<string>>? _callback;
    event AsyncEventHandler<CallbackAsyncEventArgs<string>> ICallback<string>.Callback
    {
        add
        {
            _callback += value;
        }

        remove
        {
            _callback -= value;
        }
    }
    

    public override async Task Handle(TEvent notification, CancellationToken cancellationToken)
    {
        await _backgroundTaskQueue.QueueBackgroundWorkItemAsync((token, logger) =>
           new ValueTask(ProcessSendMessageAsync(notification, logger, token)), cancellationToken);
    }

    protected override Task SendMessageAsync(TEvent @event, CancellationToken cancellationToken)
    {
        return MessageSender.Send(@event.EventName, @event.Id, @event.Entity, cancellationToken);
    }

    protected override void Dispose()
    {        
        MessageSender.AcknowlegeCallbackAsync -= AcknowlegeCallbackAsync;
        base.Dispose();
    }
}
