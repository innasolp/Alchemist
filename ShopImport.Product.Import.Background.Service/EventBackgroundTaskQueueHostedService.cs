using BackgroundTaskQueue;
using BackgroundTaskQueueService;
using Import.Service.Infrastructure;

namespace ShopImport.Product.Import.Background.Service;

internal class EventBackgroundTaskQueueHostedService([FromKeyedServices(ServiceKeys.EventBackgroundTaskQueue)] IBackgroundTaskQueue taskQueue,
    ILogger<EventBackgroundTaskQueueHostedService> logger) : BackgroundTaskQueuedHostedService(taskQueue, logger)
{
}