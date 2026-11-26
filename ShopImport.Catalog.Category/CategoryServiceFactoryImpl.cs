using Import.Catalog.Category.Interfaces;
using Import.Catalog.Category.Service.Factory;
using Import.Factory.Interfaces;
using Import.Interfaces;
using Import.Settings.Interfaces;
using Import.TreeItem;
using Microsoft.Extensions.Logging;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;

namespace ShopImport.Catalog.Category;

internal class CategoryServiceFactoryImpl<TLoadOptions, TTreeItem, TCategory>(
    ILogger<CategoryServiceImpl<TLoadOptions, TTreeItem, TCategory>> logger,
    IEnumerable<ILoaderServiceFactory<LoadData<TLoadOptions>>> loaderServiceFactories,
    IEnumerable<ITreeItemLoaderFactory<TTreeItem>> treeItemLoaderFactories,
    IEnumerable<IFactory<ICategoryItemHandler<TCategory>>> categoryItemHandlerFactories,
    IImportServiceLogFactory? logFactory = null)
    : CategoryServiceFactory<TLoadOptions, CategoryServiceImpl<TLoadOptions, TTreeItem, TCategory>, TTreeItem, TCategory>(
        logger, loaderServiceFactories, treeItemLoaderFactories, categoryItemHandlerFactories, logFactory)
    where TTreeItem : TreeItem, new()
    where TCategory : ICategory, new()
    where TLoadOptions : class
{
    public override Type GetServiceType()
    {
        return typeof(CategoryServiceImpl<TLoadOptions, TTreeItem, TCategory>);
    }

    protected override CategoryServiceImpl<TLoadOptions, TTreeItem, TCategory> Create(
        ILogger<CategoryServiceImpl<TLoadOptions, TTreeItem, TCategory>> logger,
        string name,
        ILoaderService<LoadData<TLoadOptions>> loader,
        string categorySourceUrl,
        string sourceName,
        string url,
        IEnumerable<ITreeItemLoader<TTreeItem>> categoryLoadStages,
        ICategoryItemHandler<TCategory> categoryItemHandler,
        IImportSettingsProvider importSettingsProvider,
        IImportSettings importSettings,
        TLoadOptions? categoryLoadData = null)
    {
        return new CategoryServiceImpl<TLoadOptions, TTreeItem, TCategory>(
            logger, name, loader, categorySourceUrl, sourceName, url,
            categoryLoadStages, categoryItemHandler, categoryLoadData);
    }
}

internal class CategoryServiceFactoryImpl(
    ILogger<CategoryServiceImpl> logger,
    IEnumerable<ILoaderServiceFactory<LoadData<ImportRequestOptions>>> loaderServiceFactories,
    IEnumerable<ITreeItemLoaderFactory<CategoryTreeItem>> treeItemLoaderFactories,
    IEnumerable<IFactory<ICategoryItemHandler<Import.Catalog.Category.Interfaces.Category>>> categoryItemHandlerFactories,
    IImportServiceLogFactory? logFactory = null)
    : CategoryServiceFactory<ImportRequestOptions, CategoryServiceImpl, CategoryTreeItem, Import.Catalog.Category.Interfaces.Category>(
        logger, loaderServiceFactories, treeItemLoaderFactories, categoryItemHandlerFactories, logFactory)
{
    public override Type GetServiceType()
    {
        return typeof(CategoryServiceImpl);
    }

    protected override CategoryServiceImpl Create(
        ILogger<CategoryServiceImpl> logger,
        string name,
        ILoaderService<LoadData<ImportRequestOptions>> loader,
        string categorySourceUrl,
        string sourceName,
        string url,
        IEnumerable<ITreeItemLoader<CategoryTreeItem>> categoryLoadStages,
        ICategoryItemHandler<Import.Catalog.Category.Interfaces.Category> categoryItemHandler,
        IImportSettingsProvider importSettingsProvider,
        IImportSettings importSettings,
        ImportRequestOptions? categoryLoadData = null)
    {
        return new CategoryServiceImpl(
            logger, name, loader, categorySourceUrl, sourceName, url,
            categoryLoadStages, categoryItemHandler, categoryLoadData);
    }
}
