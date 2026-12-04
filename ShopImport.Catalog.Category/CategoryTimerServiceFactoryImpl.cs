using Import.Catalog.Category.Interfaces;
using Import.Catalog.Category.Service;
using Import.Catalog.Category.Service.Factory;
using Import.Factory.Interfaces;
using Import.Interfaces;
using Import.Settings.Interfaces;
using Import.TreeItem;
using Microsoft.Extensions.Logging;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;

namespace ShopImport.Catalog.Category;

internal class CategoryTimerServiceFactoryImpl<TLoadOptions, TTreeItem, TCategory>(
    ILogger<CategoryTimerServiceImpl<TLoadOptions, TTreeItem, TCategory>> logger,
    IEnumerable<ILoaderServiceFactory<LoadData<TLoadOptions>>> loaderServiceFactories,
    IEnumerable<ITreeItemLoaderFactory<TTreeItem>> treeItemLoaderFactories,
    IEnumerable<IJsonFactory<ITreeItemLoader<TTreeItem>>> treeItemLoaderFactoriesJson,
    IEnumerable<IJsonFactory<ITreeItemLoadOptions>> treeItemLoadOptionsFactoriesJson,
    IEnumerable<IFactory<ICategoryItemHandler<TCategory>>> categoryItemHandlerFactories,
    IImportServiceLogFactory? logFactory = null)
    : CategoryTimerServiceFactory<TLoadOptions, CategoryTimerServiceImpl<TLoadOptions, TTreeItem, TCategory>, TTreeItem, TCategory>(
        logger, loaderServiceFactories, treeItemLoaderFactories, treeItemLoaderFactoriesJson, treeItemLoadOptionsFactoriesJson, categoryItemHandlerFactories, logFactory)
    where TTreeItem : TreeItem, new()
    where TCategory : ICategory, new()
    where TLoadOptions : class
{
    public override Type GetServiceType()
    {
        return typeof(CategoryTimerServiceImpl<TLoadOptions, TTreeItem, TCategory>);
    }

    protected override CategoryTimerServiceImpl<TLoadOptions, TTreeItem, TCategory> Create(
        ILogger<CategoryTimerServiceImpl<TLoadOptions, TTreeItem, TCategory>> logger,
        string name,
        ILoaderService<LoadData<TLoadOptions>> loader,
        string sourceName,
        string url,
        IEnumerable<ITreeItemLoader<TTreeItem>> categoryLoadStages,
        IEnumerable<CategoryStageOption<TLoadOptions>> categoryStageOptions,
        IEnumerable<ITreeItemLoadOptions> treeItemLoadOptions,
        ICategoryItemHandler<TCategory> categoryItemHandler,
        IImportSettingsProvider importSettingsProvider,
        IImportSettings importSettings,
        int? interval = null)
    {
        return new CategoryTimerServiceImpl<TLoadOptions, TTreeItem, TCategory>(
            logger, name, loader, sourceName, url,
            categoryLoadStages, categoryItemHandler, categoryStageOptions, treeItemLoadOptions, interval);
    }
}

internal class CategoryTimerServiceFactoryImpl(
    ILogger<CategoryTimerServiceImpl> logger,
    IEnumerable<ILoaderServiceFactory<LoadData<ImportRequestOptions>>> loaderServiceFactories,
    IEnumerable<ITreeItemLoaderFactory<CategoryTreeItem>> treeItemLoaderFactories,
    IEnumerable<IJsonFactory<ITreeItemLoader<CategoryTreeItem>>> treeItemLoaderFactoriesJson,
    IEnumerable<IJsonFactory<ITreeItemLoadOptions>> treeItemLoadOptionsFactoriesJson,
    IEnumerable<IFactory<ICategoryItemHandler<Import.Catalog.Category.Interfaces.Category>>> categoryItemHandlerFactories,
    IImportServiceLogFactory? logFactory = null)
    : CategoryTimerServiceFactory<ImportRequestOptions, CategoryTimerServiceImpl, CategoryTreeItem, Import.Catalog.Category.Interfaces.Category>(
        logger, loaderServiceFactories, treeItemLoaderFactories, treeItemLoaderFactoriesJson, treeItemLoadOptionsFactoriesJson, categoryItemHandlerFactories, logFactory)
{
    public override Type GetServiceType()
    {
        return typeof(CategoryTimerServiceImpl);
    }

    protected override CategoryTimerServiceImpl Create(
        ILogger<CategoryTimerServiceImpl> logger,
        string name,
        ILoaderService<LoadData<ImportRequestOptions>> loader,
        string sourceName,
        string url,
        IEnumerable<ITreeItemLoader<CategoryTreeItem>> categoryLoadStages,
        IEnumerable<CategoryStageOption<ImportRequestOptions>> categoryStageOptions,
        IEnumerable<ITreeItemLoadOptions> treeItemLoadOptions,
        ICategoryItemHandler<Import.Catalog.Category.Interfaces.Category> categoryItemHandler,
        IImportSettingsProvider importSettingsProvider,
        IImportSettings importSettings,
        int? interval = null)
    {
        return new CategoryTimerServiceImpl(
            logger, name, loader, sourceName, url,
            categoryLoadStages, categoryItemHandler, categoryStageOptions, treeItemLoadOptions, interval);
    }
}
