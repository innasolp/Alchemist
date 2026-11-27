using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using Import.Factory.Interfaces;
using Import.Interfaces;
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
            var loaderServiceFactories = sd.GetServices<ILoaderServiceFactory<LoadData<RequestOptions.RequestOptions>>>();
            var productItemHandlerFactories = sd.GetServices<IFactory<IProductItemHandler>>();
            var categoryPagingList = sd.GetServices<ICategoryPaging<CategoryProducts>>();
            var categorySerializerList = sd.GetServices<IItemSerializer<CategoryProducts>>();
            var categorySerializerFactoryList = sd.GetServices<IFactory<IItemSerializer<CategoryProducts>>>();
            var itemPathFormatterFactoryList = sd.GetServices<IFactory<IItemPathFormatter<ICategoryProductItem>>>();
            var keyHasherList = sd.GetServices<IKeyHasher>();
            var serviceStateRepositoryFactoryList = sd.GetServices<IServiceStateRepositoryFactory>();

            return new ShopProductsJsonStatefulServiceFactory(
                logger,
                loaderServiceFactories,
                productItemHandlerFactories,
                categoryPagingList,
                categorySerializerList,
                categorySerializerFactoryList,
                itemPathFormatterFactoryList,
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
            var loaderServiceFactories = sd.GetServices<ILoaderServiceFactory<LoadData<RequestOptions.RequestOptions>>>();
            var productItemHandlerFactories = sd.GetServices<IFactory<IProductItemHandler>>();
            var categoryPagingList = sd.GetServices<ICategoryPaging<PagingCategoryProducts>>();
            var categorySerializerList = sd.GetServices<IItemSerializer<PagingCategoryProducts>>();
            var categorySerializerFactoryList = sd.GetServices<IFactory<IItemSerializer<PagingCategoryProducts>>>();
            var itemPathFormatterFactoryList = sd.GetServices<IFactory<IItemPathFormatter<ICategoryProductItem>>>();
            var keyHasherList = sd.GetServices<IKeyHasher>();
            var serviceStateRepositoryFactoryList = sd.GetServices<IServiceStateRepositoryFactory>();

            return new ShopProductsJsonPagingStatefulServiceFactory(
                logger,
                loaderServiceFactories,
                productItemHandlerFactories,
                categoryPagingList,
                categorySerializerList,
                categorySerializerFactoryList,
                itemPathFormatterFactoryList,
                keyHasherList,
                serviceStateRepositoryFactoryList,
                loggerFactory);
        });
    }

    public static IServiceCollection AddCustomCategoryPagingJsonSerializer(this IServiceCollection services)
    {
        return services.AddScoped<IFactory<IItemSerializer<PagingCategoryProducts>>, CustomCategoryPagingJsonSerializerFactory>();
    }   

    public static IServiceCollection AddCustomCategoryJsonSerializer(this IServiceCollection services)
    {
        return services.AddScoped<IFactory<IItemSerializer<CategoryProducts>>, CustomCategoryProductsJsonSerializerFactory>();
    } 

    public static IServiceCollection AddCategoryUrlPaging(this IServiceCollection services)
    {
        return services.AddScoped<ICategoryPaging<CategoryProducts>, CategoryUrlPaging>();
    } 

    public static IServiceCollection AddCategoryItemUrlPaging(this IServiceCollection services)
    {
        return services.AddScoped<ICategoryPaging<PagingCategoryProducts>, CategoryItemUrlPaging>();
    }  

    public static IServiceCollection AddSimpleCategoryPaging(this IServiceCollection services)
    {
        return services.AddScoped<ICategoryPaging<CategoryProducts>, SimpleCategoryPaging>();
    } 

    public static IServiceCollection  AddSimpleProductItemPathFormatter(this IServiceCollection services)
    {
        return services.AddScoped<IFactory<IItemPathFormatter<ICategoryProductItem>>, SimpleProductItemPathFormatterFactory>();
    }

    public static IServiceCollection  AddUriProductItemPathFormatter(this IServiceCollection services)
    {
        return services.AddScoped<IFactory<IItemPathFormatter<ICategoryProductItem>>, UriProductItemPathFormatterFactory>();
    }
}