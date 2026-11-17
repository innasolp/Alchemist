using BackgroundTaskQueue;
using BackgroundTaskQueueService;

namespace ShopImport.Settings.RestAPI;

internal class ShopSettingsBackgroundTaskQueuedHostedService(IBackgroundTaskQueue taskQueue, ILogger<ShopSettingsBackgroundTaskQueuedHostedService> logger) 
    : BackgroundTaskQueuedHostedService(taskQueue, logger)
{
}
