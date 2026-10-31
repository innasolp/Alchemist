using Alchemist.BackgroundQueueItemHandler;
using Import.Catalog.Category.Interfaces;
using Alchemist.Product.CategoryData;
using Alchemist.Product.Entities;
using BackgroundTaskQueue;
using Message.Interfaces;
using Import.TreeItem;

namespace Alchemist.Product.Category.ImportItemHandler;

internal class CategoryQueueItemHandler(IBackgroundTaskQueue backgroundTaskQueue, IMessageSender messageSender, string methodName) 
    : QueueItemHandler<IImportCategory<Category>, ImportShopCategoryCommand>(backgroundTaskQueue, messageSender, methodName), ICategoryItemHandler<Category>
{
    protected override async Task<ImportShopCategoryCommand> ConvertToImportEntity(IImportCategory<Category> item)
    {
        return new ImportShopCategoryCommand(ConvertToImportCategoryItem(item.Category, item.SourceName, item.SourceUrl));
    }

    protected override string GetUrl(IImportCategory<Category> item)
    {
        return item.Category.Url;
    }
     
    private static CategoryData.CategoryData ConvertToImportCategoryItem(ITreeItem categoryItem, string shopName, string shopUrl)
    {
        return new CategoryData.CategoryData
        {
            ParentCategory = categoryItem.ItemParent != null
                ? new ShopCategory { Category = categoryItem.ItemParent.Name, ItemId = categoryItem.ItemParent.Id, Url = categoryItem.ItemParent.Url }
                : null,
            ShopCategory = new ShopCategory { Category = categoryItem.Name, ItemId = categoryItem.Id, Url = categoryItem.Url  },
            ShopName = shopName,
            ShopUrl = shopUrl
        };
    }
}