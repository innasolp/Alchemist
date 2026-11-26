using Import.Catalog.Category.Interfaces;
using Import.Catalog.Category.Service;
using Import.Catalog.Category.Service.Factory;
using Import.Interfaces;
using Import.TreeItem;
using Microsoft.Extensions.Logging;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;

namespace ShopImport.Catalog.Category;

internal class CategoryServiceImpl<TLoadOptions, TTreeItem, TCategory>(
    ILogger<CategoryServiceImpl<TLoadOptions, TTreeItem, TCategory>> logger,
    string name,
    ILoaderService<LoadData<TLoadOptions>> loader,
    string categorySourceUrl,
    string sourceName,
    string url,
    IEnumerable<ITreeItemLoader<TTreeItem>> categoryLoadStages,
    ICategoryItemHandler<TCategory> itemHandler,
    TLoadOptions? categoryLoadData = null)
    : CategoryService<TLoadOptions, TTreeItem, TCategory>(
        logger, name, loader, categorySourceUrl, sourceName, url, categoryLoadStages, itemHandler, categoryLoadData)
    where TTreeItem : TreeItem, new()
    where TCategory : ICategory, new()
    where TLoadOptions : class
{
}

internal class CategoryServiceImpl(
    ILogger<CategoryServiceImpl> logger,
    string name,
    ILoaderService<LoadData<ImportRequestOptions>> loader,
    string categorySourceUrl,
    string sourceName,
    string url,
    IEnumerable<ITreeItemLoader<CategoryTreeItem>> categoryLoadStages,
    ICategoryItemHandler<Import.Catalog.Category.Interfaces.Category> itemHandler,
    ImportRequestOptions? categoryLoadData = null)
    : CategoryServiceImpl<ImportRequestOptions, CategoryTreeItem, Import.Catalog.Category.Interfaces.Category>(
        logger, name, loader, categorySourceUrl, sourceName, url, categoryLoadStages, itemHandler, categoryLoadData)
{
}

