using BackgroundTaskQueue;
using Import.Catalog.Product.Interfaces;
using Import.Factory.Interfaces;
using Import.Settings.Interfaces;
using Message.Interfaces;

namespace ShopImport.Product.BeautyAndHealth.ImportItemHandler;

internal class BeautyAndHealthProductItemHandlerFactory(IBackgroundTaskQueue backgroundTaskQueue, IMessageSender messageSender, string methodName)
    : IFactory<IProductItemHandler>
{
    private const string ProductJsonSettings = "ProductJsonSettings";

    public IProductItemHandler Create(IImportSettingsProvider importSettingsProvider, IImportSettings importSettings)
    {
        if (!importSettingsProvider.TryGetService<JsonSettings>(importSettings, ProductJsonSettings, out var productJsonSettings)
            || productJsonSettings is null)
        {
            if(importSettingsProvider.TryGetString(importSettings, "Name", out var name))
                  throw new InvalidOperationException($"Settings {ProductJsonSettings} in {name} not found  or invalid.");

            throw new InvalidOperationException($"{ProductJsonSettings} not found or invalid.");
        }

        return new BeautyAndHealthProductQueueItemHandler(backgroundTaskQueue, messageSender, methodName, productJsonSettings);
    }

    public Type GetServiceType() => typeof(BeautyAndHealthProductQueueItemHandler);
}