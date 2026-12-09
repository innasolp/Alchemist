using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Data.Common;
using System.Text.Json;

namespace Db.Infrastructure.EF.Outbox;

internal class OutboxBackgroundService<TDbContext>(ILogger<OutboxBackgroundService<TDbContext>> logger, 
                IServiceScopeFactory serviceScopeFactory, 
                object? eventHandlerKey = null,
                TimeSpan? pollingInterval = null) 
   : BackgroundService
    where TDbContext : DbContext
{
    private readonly ILogger<OutboxBackgroundService<TDbContext>> _logger = logger;

    private readonly IServiceScopeFactory _serviceScopeFactory = serviceScopeFactory;

    // Wait between polling cycles. A longer interval avoids waking up every
    // second while idle, reducing unnecessary CPU usage.
    private readonly TimeSpan _pollingInterval = ValidatePollingInterval(pollingInterval);

    private const int _hoursToKeepConfirmedMessages = 1;

    private static TimeSpan ValidatePollingInterval(TimeSpan? pollingInterval)
    {
        var interval = pollingInterval ?? TimeSpan.FromSeconds(5);

        if (interval <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(pollingInterval), interval, "Polling interval must be greater than zero.");

        return interval;
    }

    private const int MaxHandleRetryCount = 5;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _serviceScopeFactory.CreateScope();
            using var context = scope.ServiceProvider.GetRequiredService<TDbContext>();

            using var connection = context.Database.GetDbConnection();

            try
            {
                if (connection.State != ConnectionState.Open)
                {
                    await connection.OpenAsync(stoppingToken);
                }

                IEnumerable<MessageEntry> needInHandlingEvents = await connection.GetEventsNeedingHandling();

                foreach (var @event in needInHandlingEvents)
                {
                    using var handleTransaction = await context.Database.BeginTransactionAsync(stoppingToken);
                    try
                    {
                        await ProcessMessageAsync(scope, context, connection, @event, stoppingToken);
                        await context.UpdateEventStateAsync(@event.Id, OutboxMessageState.Processing.ToString(), stoppingToken);
                        await handleTransaction.CommitAsync(stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Handling message failed");

                        await handleTransaction.RollbackAsync(stoppingToken);
                    }
                }

                using var processingTransaction = await context.Database.BeginTransactionAsync(stoppingToken);
                try
                {
                    await context.ConfirmEventsIfNoProcessingHandlers(stoppingToken);

                    await context.DoCleanupAsync(_hoursToKeepConfirmedMessages, stoppingToken);

                    await processingTransaction.CommitAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Processing message statuses failed");

                    await processingTransaction.RollbackAsync(stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outbox background error");
            }

            await Task.Delay(_pollingInterval, stoppingToken);
        }
    }

    private async Task ProcessMessageAsync(IServiceScope scope, TDbContext dbContext, DbConnection dbConnection, MessageEntry messageEntry, CancellationToken cancellationToken = default)
    {
        var entityType = OutboxTypeResolver.Resolve(messageEntry.EventType)
            ?? throw new ArgumentException($"Message type {messageEntry.EventType} not found.", nameof(messageEntry));

        var entity = JsonSerializer.Deserialize(messageEntry.Payload, entityType);

        var eventType = typeof(IdentifiedEvent<>).MakeGenericType(entityType);
        var handlerType = typeof(IEventHandler<,>).MakeGenericType(entityType, eventType);

        var handlers = eventHandlerKey is not null
            ? [.. scope.ServiceProvider.GetKeyedServices(handlerType, eventHandlerKey)]
            :  scope.ServiceProvider.GetServices(handlerType).ToList();

        var messageHandlerEntries = await dbConnection.GetEventMessageHandlerEntriesAsync(messageEntry.Id);

        if (handlers.Count > 0)
            foreach (var handler in handlers)
            {
                var messageHandlerEntry = messageHandlerEntries.FirstOrDefault(mh => mh.HandlerType == handler.GetType().FullName);

                if (messageHandlerEntry == null || (messageHandlerEntry.State == OutboxMessageState.Failed.ToString() && messageHandlerEntry.RetryCount < MaxHandleRetryCount))
                {
                    var messageHandlerId = messageHandlerEntry?.Id ?? Guid.NewGuid();

                    if (messageHandlerEntry == null)
                        await dbContext.CreateMessageHandlerEntryIfNotExistsAsync(
                        new MessageHandlerEntry
                        {
                            Id = messageHandlerId,
                            MessageId = messageEntry.Id,
                            HandlerType = handler.GetType().FullName
                        }, cancellationToken);

                    await HandleMessage(messageEntry, entity, eventType, handlerType, handler, messageHandlerId, cancellationToken);
                }
            }
        else
            await dbContext.UpdateEventStateAsync(messageEntry.Id, OutboxMessageState.Confirmed.ToString(), cancellationToken);
    }

    private async Task HandleMessage(MessageEntry messageEntry, object? entity, Type eventType, Type handlerType, object? handler, Guid messageHandlerId, CancellationToken cancellationToken)
    {
        var method = handlerType
                    .GetInterfaces()
                    .Append(typeof(INotificationHandler<>))
                    .Select(i => i.GetMethod(nameof(INotificationHandler<INotification>.Handle)))
                    .FirstOrDefault(m => m != null);

        if (method == null)
            throw new InvalidOperationException($"Handle method not found on handler type {handlerType.FullName}.");

        var @event = Activator.CreateInstance(eventType, messageHandlerId.ToString(), entity, messageEntry.Category, messageEntry.CreatedAt);

        var callback = handler as ICallback<string>;
        Task? handle = null;
        bool callbackRegistered = false;

        try
        {
            handle = method.Invoke(handler, [@event, cancellationToken]) as Task;

            if (handle == null)
                throw new InvalidOperationException("Handle method returned null.");

            if (callback != null)
            {
                callback.Callback += EventHandleCallback;
                callbackRegistered = true;
            }

            await handle;
        }
        catch (Exception ex)
        {
            UnsubscribeEventHandleCallback(callback);
            await UpdateMessageHandlerEntryAsync(messageHandlerId, OutboxMessageState.Failed.ToString(), ex.Message, cancellationToken);
        }

        if (handle is not null)
        {
            var state = callbackRegistered ? OutboxMessageState.Processing.ToString() : OutboxMessageState.Confirmed.ToString();
            await UpdateMessageHandlerEntryAsync(messageHandlerId, state, cancellationToken: cancellationToken);
        }
    }

    private void UnsubscribeEventHandleCallback(ICallback<string>? callback)
    {
        if (callback != null)
            callback.Callback -= EventHandleCallback;
    }

    private async Task UpdateMessageHandlerEntryAsync(Guid id, string state, string? error = null, CancellationToken cancellationToken = default)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetRequiredService<TDbContext>();

        await context.UpdateMessageHandlerEntryAsync(id, state, error, cancellationToken);
    }

    private async Task EventHandleCallback(object? sender, CallbackAsyncEventArgs<string> e)
    {
        try
        {
            var state = e.Exception == null ? OutboxMessageState.Confirmed.ToString() : OutboxMessageState.Failed.ToString();
            await UpdateMessageHandlerEntryAsync(Guid.Parse(e.Value),
                state,
                e.Exception?.Message, e.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Acknowledgement request {e.Value} failed.");
        }

        UnsubscribeEventHandleCallback(sender as ICallback<string>);
    }
}