using BackgroundTaskQueue;
using BackgroundTaskQueueService;

namespace ShopImport.Product.Import.Background.Service;

internal class ImportBackgroundTaskQueueHostedService([FromKeyedServices("ImportBackgroundTaskQueue")] IBackgroundTaskQueue taskQueue,
    ILogger<ImportBackgroundTaskQueueHostedService> logger) : BackgroundTaskQueuedHostedService(taskQueue, logger)
{
}