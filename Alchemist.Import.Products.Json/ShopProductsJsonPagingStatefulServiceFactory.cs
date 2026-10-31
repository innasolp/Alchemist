using Import.Catalog.Product.Factory.Interfaces;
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

internal class ShopProductsJsonPagingStatefulServiceFactory(ILogger<ShopProductsJsonPagingStatefulService> logger,
    IEnumerable<ILoaderServiceFactory> loaderServiceFactories,
    IEnumerable<IProductItemHandlerFactory> productItemHandlerFactories,
    IEnumerable<ICategoryPaging<PagingCategoryProducts>> categoryPagingList,
    IEnumerable<IItemSerializer<PagingCategoryProducts>> categorySerializerList,
    IEnumerable<IKeyHasher> keyHasherList,
    IEnumerable<IServiceStateRepositoryFactory> serviceStateRepositoryFactoryList,
    IImportServiceLogFactory? logFactory = null)
    : ProductStatefulServiceFactory<ShopProductsJsonPagingStatefulService,
        PagingCategoryProducts,
    Infrastructure.Product,
    ProductCatalogCategory,
    ProductJsonServiceOptions>(logger, loaderServiceFactories, productItemHandlerFactories, categoryPagingList, categorySerializerList, keyHasherList, serviceStateRepositoryFactoryList, logFactory)
{
    protected override ShopProductsJsonPagingStatefulService
        Create(IImportSettingsProvider importSettingsProvider,
        IImportSettings importSettings,
        ILogger<ShopProductsJsonPagingStatefulService> logger,
        string name,
        ILoaderService loader,
        IEnumerable<IProductCatalogCategory> catalogCategories,
        IProductItemHandler productItemHandler,
        string productPathFormat,
        string categoryPathFormat,
        string sourceName,
        string url,
        ICategoryPaging<PagingCategoryProducts> categoryPaging,
        IItemSerializer<PagingCategoryProducts> categorySerializer,
        ProductJsonServiceOptions productServiceOptions,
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
            productServiceOptions,
            keyHasher,
            serviceStateRepository);
    }
    //public override IService Create(string name, IImportSource importSource, IImportSettings importSettings)
    //{
    //    var (serviceLogger,
    //    loader,
    //    productServiceOptions,
    //     productItemHandler,
    //     categoryPaging,
    //     categorySerializer,
    //     catalogCategories,
    //     productPathFormat,
    //     categoryPathFormat) = GetProductServiceParameters(name, importSource, importSettings);

    //    var (keyHasher, serviceStateRepository) = GetProductStatefulServiceParameters(name, importSettings);
    //    return new ShopProductsJsonPagingStatefulService(
    //        serviceLogger,
    //        name,
    //        loader,
    //        importSource.Url,
    //        catalogCategories,
    //        productItemHandler,
    //        productPathFormat,
    //        categoryPathFormat,
    //        importSource.Name,
    //        categoryPaging,
    //        categorySerializer,
    //        productServiceOptions,
    //        keyHasher,
    //        serviceStateRepository);
    //}

    public override Type GetServiceType() => typeof(ShopProductsJsonPagingStatefulService);
}