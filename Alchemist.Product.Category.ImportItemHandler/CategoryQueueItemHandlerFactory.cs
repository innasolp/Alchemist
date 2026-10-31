using BackgroundTaskQueue;
using Import.Catalog.Category.Factory.Interfaces;
using Import.Catalog.Category.Interfaces;
using Import.Settings.Interfaces;
using Message.Interfaces;

namespace Alchemist.Product.Category.ImportItemHandler;

internal class CategoryQueueItemHandlerFactory(IBackgroundTaskQueue backgroundTaskQueue, IMessageSender messageSender) 
    : ICategoryItemHandlerFactory<Category>
{
    private const string MethodNameKey = "MethodName";

    public ICategoryItemHandler<Category> Create(IImportSettingsProvider importSettingsProvider, IImportSettings importSettings)
    {
        var methodName = importSettings.Services[MethodNameKey]!.ToString()!;
        return new CategoryQueueItemHandler(backgroundTaskQueue, messageSender, methodName);
    }

    public Type GetServiceType() => typeof(CategoryQueueItemHandler);
}