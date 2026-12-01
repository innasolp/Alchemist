using BackgroundTaskQueue;
using Import.Catalog.Category.Interfaces;
using Message.Interfaces;
using ShopImport.BackgroundQueueItemHandler;
using ShopImport.Product.Entities;
using CategoryItem = Import.Catalog.Category.Interfaces.Category;
using CategoryDataModel = ShopImport.Product.CategoryData.CategoryData;

namespace ShopImport.Product.Import.Background.Service.IntegrationTest.Infrastructure;

/// <summary>
/// Тестовый хендлер категорий для интеграционных тестов.
/// Наследуется от <see cref="QueueItemHandler{T,TDataItem}"/>, поэтому ставит объект
/// в <see cref="IBackgroundTaskQueue"/>, а затем он отправляется через <see cref="IMessageSender"/>
/// и принимается importReceiver в тесте.
/// </summary>
internal sealed class TestCategoryQueueItemHandler(
    IBackgroundTaskQueue backgroundTaskQueue,
    IMessageSender messageSender,
    string processMethodName)
    : QueueItemHandler<IImportCategory<CategoryItem>, CategoryDataModel>(backgroundTaskQueue, messageSender, processMethodName),
      ICategoryItemHandler<CategoryItem>
{
    protected override string GetUrl(IImportCategory<CategoryItem> item) => item.Category.Url;

    protected override Task<CategoryDataModel> ConvertToImportEntity(IImportCategory<CategoryItem> item)
    {
        return Task.FromResult(new CategoryDataModel
        {
            ShopCategory = new ShopCategory
            {
                Category = item.Category.Name,
                ItemId = item.Category.ItemId,
                Url = item.Category.Url
            },
            ShopName = item.SourceName,
            ShopUrl = item.SourceUrl
        });
    }
}
