using ShopImport.BackgroundQueueItemHandler;
using Import.Catalog.Category.Interfaces;
using ShopImport.Product.CategoryData;
using ShopImport.Product.Entities;
using BackgroundTaskQueue;
using Message.Interfaces;

namespace ShopImport.Product.Category.ImportItemHandler;

internal class CategoryQueueItemHandler(IBackgroundTaskQueue backgroundTaskQueue, IMessageSender messageSender, string methodName)
    : QueueItemHandler<IImportCategory<Import.Catalog.Category.Interfaces.Category>, ImportShopCategoryCommand>(backgroundTaskQueue, messageSender, methodName),
    ICategoryItemHandler<Import.Catalog.Category.Interfaces.Category>
{
    protected override async Task<ImportShopCategoryCommand> ConvertToImportEntity(IImportCategory<Import.Catalog.Category.Interfaces.Category> item)
    {
        return new ImportShopCategoryCommand(ConvertToImportCategoryItem(item.Category, item.SourceName, item.SourceUrl, item.IsParent));
    }

    protected override string GetUrl(IImportCategory<Import.Catalog.Category.Interfaces.Category> item)
    {
        return item.Category.Url;
    }

    private static CategoryData.CategoryData ConvertToImportCategoryItem(Import.Catalog.Category.Interfaces.Category categoryItem, string shopName, string shopUrl, bool isParent)
    {
        return new CategoryData.CategoryData
        {
            ParentCategory = categoryItem.ParentItemId != null
                ? new ShopCategory
                {
                    Category = categoryItem.ParentName!,
                    ItemId = categoryItem.ParentItemId.Value,
                    Url = categoryItem.ParentItemUrl
                }
                : null,
            ShopCategory = new ShopCategory { 
                Category = categoryItem.Name, 
                ItemId = categoryItem.ItemId, 
                Url = categoryItem.Url,
                IsParent = isParent  },
            ShopName = shopName,
            ShopUrl = shopUrl
        };
    }
}