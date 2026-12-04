using Import.Catalog.Category.Interfaces;
using Import.Catalog.Category.Service;
using Import.Catalog.Category.Service.Factory;
using Import.Interfaces;
using Import.TreeItem;
using Microsoft.Extensions.Logging;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;

namespace ShopImport.Catalog.Category;

internal class CategoryTimerServiceImpl<TLoadOptions, TTreeItem, TCategory>(
    ILogger<CategoryTimerServiceImpl<TLoadOptions, TTreeItem, TCategory>> logger,
    string name,
    ILoaderService<LoadData<TLoadOptions>> loader,
    string sourceName,
    string url,
    IEnumerable<ITreeItemLoader<TTreeItem>> categoryLoadStages,
    ICategoryItemHandler<TCategory> itemHandler,
    IEnumerable<CategoryStageOption<TLoadOptions>> categoryStageOptions,
    IEnumerable<ITreeItemLoadOptions> treeItemLoadOptions,
    int? timerSecondsInterval = null)
    : CategoryTimerService<TLoadOptions, TTreeItem, TCategory>(
        logger, name, loader, sourceName, url, categoryLoadStages, itemHandler, categoryStageOptions, treeItemLoadOptions, timerSecondsInterval)
    where TTreeItem : TreeItem, new()
    where TCategory : ICategory, new()
    where TLoadOptions : class
{
}

internal class CategoryTimerServiceImpl(
    ILogger<CategoryTimerServiceImpl> logger,
    string name,
    ILoaderService<LoadData<ImportRequestOptions>> loader,
    string sourceName,
    string url,
    IEnumerable<ITreeItemLoader<CategoryTreeItem>> categoryLoadStages,
    ICategoryItemHandler<Import.Catalog.Category.Interfaces.Category> itemHandler,
    IEnumerable<CategoryStageOption<ImportRequestOptions>> categoryStageOptions,
    IEnumerable<ITreeItemLoadOptions> treeItemLoadOptions,
    int? timerSecondsInterval = null)
    : CategoryTimerServiceImpl<ImportRequestOptions, CategoryTreeItem, Import.Catalog.Category.Interfaces.Category>(
        logger, name, loader, sourceName, url, categoryLoadStages, itemHandler, categoryStageOptions, treeItemLoadOptions, timerSecondsInterval)
{
}
