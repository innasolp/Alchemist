using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using Import.Catalog.Product.Service.Stateful.Factory;
using Import.Factory.Interfaces;
using Import.Interfaces;
using Import.KeyHash;
using Import.ServiceState;
using Import.Settings.Interfaces;
using Microsoft.Extensions.Logging;
using ShopImport.Catalog.Products.Infrastructure;

namespace ShopImport.Catalog.Products;

internal class CustomCategoryProductsJsonSerializer(JsonSettings productCategoryJsonSettings) 
 : CustomCategoryJsonSerializer<CategoryProducts>(productCategoryJsonSettings)
{
}

internal class CustomCategoryProductsJsonSerializerFactory 
: CustomCategoryJsonSerializerFactory<CustomCategoryProductsJsonSerializer, CategoryProducts>
{
    protected override CustomCategoryProductsJsonSerializer CreateSerializer(JsonSettings productCategoryJsonSettings) 
    => new(productCategoryJsonSettings);
}

internal class ShopProductsJsonStatefulServiceFactory(ILogger<ShopProductsJsonStatefulService> logger,
    IEnumerable<ILoaderServiceFactory> loaderServiceFactories,
    IEnumerable<IFactory<IProductItemHandler>> productItemHandlerFactories,
    IEnumerable<ICategoryPaging<CategoryProducts>> categoryPagingList,
    IEnumerable<IItemSerializer<CategoryProducts>> categorySerializerList,
    IEnumerable<IFactory<IItemSerializer<CategoryProducts>>> categorySerializerFactoryList,
    IEnumerable<IKeyHasher> keyHasherList,
    IEnumerable<IServiceStateRepositoryFactory> serviceStateRepositoryFactoryList,
    IImportServiceLogFactory? logFactory = null) : ProductStatefulServiceFactory<ShopProductsJsonStatefulService,
        CategoryProducts,
    Infrastructure.Product,
    ProductCatalogCategory,
    ProductServiceOptions>(logger,
     loaderServiceFactories,
     productItemHandlerFactories,
     categoryPagingList, 
    categorySerializerList, 
    categorySerializerFactoryList, 
    keyHasherList,
     serviceStateRepositoryFactoryList, 
     logFactory)
{
    protected override ShopProductsJsonStatefulService Create(IImportSettingsProvider importSettingsProvider,
     IImportSettings importSettings,
        ILogger<ShopProductsJsonStatefulService> logger,
        string name,
        ILoaderService loader,
        IEnumerable<IProductCatalogCategory> catalogCategories,
        IProductItemHandler productItemHandler, string productPathFormat,
        string categoryPathFormat,
        string sourceName,
        string url,
        ICategoryPaging<CategoryProducts> categoryPaging,
        IItemSerializer<CategoryProducts> categorySerializer,
        ProductServiceOptions productServiceOptions,
        IKeyHasher keyHasher,
        IServiceStateRepository serviceStateRepository)
    {
        return new ShopProductsJsonStatefulService(
            logger,
            name,
            loader,
            url,
            catalogCategories,
            productItemHandler,
            productPathFormat,
            categoryPathFormat,
            sourceName,
            categoryPaging,
            categorySerializer,
            productServiceOptions,
            keyHasher,
            serviceStateRepository);
    }
    public override Type GetServiceType() => typeof(ShopProductsJsonStatefulService);
}