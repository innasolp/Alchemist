using BackgroundTaskQueue;
using Import.Catalog.Product.Factory.Interfaces;
using Import.Catalog.Product.Interfaces;
using Import.Settings.Interfaces;
using Message.Interfaces;

namespace Alchemist.Product.BeautyAndHealth.ImportItemHandler;

internal class BeautyAndHealthProductItemHandlerFactory(IBackgroundTaskQueue backgroundTaskQueue, IMessageSender messageSender)
    : IProductItemHandlerFactory
{
    private const string ProductJsonSettings = "ProductJsonSettings";
    private const string MethodNameKey = "MethodName";

    public IProductItemHandler Create(IImportSettingsProvider importSettingsProvider, IImportSettings importSettings)
    {
        if(!importSettingsProvider.TryGetService<JsonSettings>(importSettings, ProductJsonSettings, out var productJsonSettings)
            || productJsonSettings is null)
            throw new Exception();

        var methodName = importSettings.Services[MethodNameKey]!.ToString()!;
        
        return new BeautyAndHealthProductQueueItemHandler(backgroundTaskQueue, messageSender, methodName, productJsonSettings);
    }

    public Type GetServiceType() => typeof(BeautyAndHealthProductQueueItemHandler);
}