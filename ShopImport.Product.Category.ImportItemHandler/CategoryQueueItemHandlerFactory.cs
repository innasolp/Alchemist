using BackgroundTaskQueue;
using Import.Catalog.Category.Factory.Interfaces;
using Import.Catalog.Category.Interfaces;
using Import.Settings.Interfaces;
using Message.Interfaces;

namespace ShopImport.Product.Category.ImportItemHandler;

internal class CategoryQueueItemHandlerFactory(IBackgroundTaskQueue backgroundTaskQueue, IMessageSender messageSender, string methodName)
    : ICategoryItemHandlerFactory<Import.Catalog.Category.Interfaces.Category>
{
    public ICategoryItemHandler<Import.Catalog.Category.Interfaces.Category> Create(IImportSettingsProvider importSettingsProvider, IImportSettings importSettings)
    {
        return new CategoryQueueItemHandler(backgroundTaskQueue, messageSender, methodName);
    }

    public Type GetServiceType() => typeof(CategoryQueueItemHandler);
}