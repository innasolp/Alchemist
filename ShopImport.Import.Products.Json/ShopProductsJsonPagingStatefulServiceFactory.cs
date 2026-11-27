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
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;

namespace ShopImport.Catalog.Products;

internal class CustomPagingCategoryProductsJsonSerializer(JsonSettings productCategoryJsonSettings) 
 : CustomCategoryJsonSerializer<PagingCategoryProducts>(productCategoryJsonSettings)
{
    
}

internal class CustomCategoryPagingJsonSerializerFactory 
: CustomCategoryJsonSerializerFactory<CustomPagingCategoryProductsJsonSerializer, PagingCategoryProducts>
{
    protected override CustomPagingCategoryProductsJsonSerializer CreateSerializer(JsonSettings productCategoryJsonSettings) 
    => new(productCategoryJsonSettings);
}

internal class ShopProductsJsonPagingStatefulServiceFactory(ILogger<ShopProductsJsonPagingStatefulService> logger,
    IEnumerable<ILoaderServiceFactory<LoadData<ImportRequestOptions>>> loaderServiceFactories,
    IEnumerable<IFactory<IProductItemHandler>> productItemHandlerFactories,
    IEnumerable<ICategoryPaging<PagingCategoryProducts>> categoryPagingList,
    IEnumerable<IItemSerializer<PagingCategoryProducts>> categorySerializerList,
    IEnumerable<IFactory<IItemSerializer<PagingCategoryProducts>>> categorySerializerFactoryList,
    IEnumerable<IFactory<IItemPathFormatter<ICategoryProductItem>>> itemPathFormatterFactoryList,
    IEnumerable<IKeyHasher> keyHasherList,
    IEnumerable<IServiceStateRepositoryFactory> serviceStateRepositoryFactoryList,
    IImportServiceLogFactory? logFactory = null)
    : ProductStatefulServiceFactory<ImportRequestOptions, ShopProductsJsonPagingStatefulService,
        PagingCategoryProducts,
    Infrastructure.Product,
    ProductCatalogCategory,
    ProductServiceOptions<ImportRequestOptions>>(logger,
    loaderServiceFactories,
     productItemHandlerFactories,
      categoryPagingList,
       categorySerializerList,
       categorySerializerFactoryList,
       itemPathFormatterFactoryList,
        keyHasherList,
         serviceStateRepositoryFactoryList,
          logFactory)
{
    protected override ShopProductsJsonPagingStatefulService
        Create(IImportSettingsProvider importSettingsProvider,
        IImportSettings importSettings,
        ILogger<ShopProductsJsonPagingStatefulService> logger,
        string name,
        ILoaderService<LoadData<ImportRequestOptions>> loader,
        IEnumerable<IProductCatalogCategory> catalogCategories,
        IProductItemHandler productItemHandler,
        string productPathFormat,
        string categoryPathFormat,
        string sourceName,
        string url,
        ICategoryPaging<PagingCategoryProducts> categoryPaging,
        IItemSerializer<PagingCategoryProducts> categorySerializer,
        IItemPathFormatter<ICategoryProductItem> productItemPathFormatter,
        ProductServiceOptions<ImportRequestOptions> productServiceOptions,
        IKeyHasher keyHasher,
        IServiceStateRepository serviceStateRepository)
    {
        return new ShopProductsJsonPagingStatefulService(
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
            productItemPathFormatter,
            productServiceOptions,
            keyHasher,
            serviceStateRepository);
    }

    public override Type GetServiceType() => typeof(ShopProductsJsonPagingStatefulService);
}