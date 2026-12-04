using Import.Catalog.Category.Interfaces;
using Import.Catalog.Category.Service.Factory;
using Import.Factory.Interfaces;
using Import.Interfaces;
using Import.TreeItem;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;

namespace ShopImport.Catalog.Category;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddCategoryService(this IServiceCollection services)
    {
        return services.AddScoped<IServiceFactory>(sd =>
        {
            var logger = sd.GetRequiredService<ILogger<CategoryServiceImpl>>();
            var loggerFactory = sd.GetRequiredService<IImportServiceLogFactory>();
            var loaderServiceFactories = sd.GetServices<ILoaderServiceFactory<LoadData<ImportRequestOptions>>>();
            var treeItemLoaderFactories = sd.GetServices<ITreeItemLoaderFactory<CategoryTreeItem>>();
            var treeItemLoaderFactoriesJson = sd.GetServices<IJsonFactory<ITreeItemLoader<CategoryTreeItem>>>();
            var treeItemLoadOptionsFactoriesJson = sd.GetServices<IJsonFactory<ITreeItemLoadOptions>>();
            var categoryItemHandlerFactories = sd.GetServices<IFactory<ICategoryItemHandler<Import.Catalog.Category.Interfaces.Category>>>();
            return new CategoryServiceFactoryImpl(logger,
            loaderServiceFactories,
            treeItemLoaderFactories,
            treeItemLoaderFactoriesJson,
            treeItemLoadOptionsFactoriesJson,
            categoryItemHandlerFactories,
            loggerFactory);
        });
    }    

    public static IServiceCollection AddCategoryTimerService(this IServiceCollection services)
    {
        return services.AddScoped<IServiceFactory>(sd =>
        {
            var logger = sd.GetRequiredService<ILogger<CategoryTimerServiceImpl>>();
            var loggerFactory = sd.GetRequiredService<IImportServiceLogFactory>();
            var loaderServiceFactories = sd.GetServices<ILoaderServiceFactory<LoadData<ImportRequestOptions>>>();
            var treeItemLoaderFactories = sd.GetServices<ITreeItemLoaderFactory<CategoryTreeItem>>();
            var treeItemLoaderFactoriesJson = sd.GetServices<IJsonFactory<ITreeItemLoader<CategoryTreeItem>>>();
            var treeItemLoadOptionsFactoriesJson = sd.GetServices<IJsonFactory<ITreeItemLoadOptions>>();
            var categoryItemHandlerFactories = sd.GetServices<IFactory<ICategoryItemHandler<Import.Catalog.Category.Interfaces.Category>>>();
            return new CategoryTimerServiceFactoryImpl(logger,
            loaderServiceFactories,
            treeItemLoaderFactories,
            treeItemLoaderFactoriesJson,
            treeItemLoadOptionsFactoriesJson,
            categoryItemHandlerFactories,
            loggerFactory);
        });
    }
}