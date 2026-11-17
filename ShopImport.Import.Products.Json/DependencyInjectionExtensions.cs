using Import.Catalog.Product.Factory.Interfaces;
using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using Import.Factory.Interfaces;
using Import.KeyHash;
using Import.ServiceState;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ShopImport.Catalog.Products.Infrastructure;

namespace ShopImport.Catalog.Products;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddProductJsonStatefulService(this IServiceCollection services)
    {
        return services.AddScoped<IServiceFactory>(sd =>
        {
            var logger = sd.GetRequiredService<ILogger<ShopProductsJsonStatefulService>>();
            var loggerFactory = sd.GetService<IImportServiceLogFactory>();
            var loaderServiceFactories = sd.GetServices<ILoaderServiceFactory>();
            var productItemHandlerFactories = sd.GetServices<IProductItemHandlerFactory>();
            var categoryPagingList = sd.GetServices<ICategoryPaging<CategoryProducts>>();
            var categorySerializerList = sd.GetServices<IItemSerializer<CategoryProducts>>();
            var keyHasherList = sd.GetServices<IKeyHasher>();
            var serviceStateRepositoryFactoryList = sd.GetServices<IServiceStateRepositoryFactory>();

            return new ShopProductsJsonStatefulServiceFactory(
                logger,
                loaderServiceFactories,
                productItemHandlerFactories,
                categoryPagingList,
                categorySerializerList,
                keyHasherList,
                serviceStateRepositoryFactoryList,
                loggerFactory);
        });
    }
    public static IServiceCollection AddProductJsonPagingStatefulService(this IServiceCollection services)
    {
        return services.AddScoped<IServiceFactory>(sd =>
        {
            var logger = sd.GetRequiredService<ILogger<ShopProductsJsonPagingStatefulService>>();
            var loggerFactory = sd.GetService<IImportServiceLogFactory>();
            var loaderServiceFactories = sd.GetServices<ILoaderServiceFactory>();
            var productItemHandlerFactories = sd.GetServices<IProductItemHandlerFactory>();
            var categoryPagingList = sd.GetServices<ICategoryPaging<PagingCategoryProducts>>();
            var categorySerializerList = sd.GetServices<IItemSerializer<PagingCategoryProducts>>();
            var keyHasherList = sd.GetServices<IKeyHasher>();
            var serviceStateRepositoryFactoryList = sd.GetServices<IServiceStateRepositoryFactory>();

            return new ShopProductsJsonPagingStatefulServiceFactory(
                logger,
                loaderServiceFactories,
                productItemHandlerFactories,
                categoryPagingList,
                categorySerializerList,
                keyHasherList,
                serviceStateRepositoryFactoryList,
                loggerFactory);
        });
    }

}