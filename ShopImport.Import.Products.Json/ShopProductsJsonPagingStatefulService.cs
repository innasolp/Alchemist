using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using Import.Catalog.Product.Service.Stateful;
using Import.Interfaces;
using Import.KeyHash;
using Import.ServiceState;
using Microsoft.Extensions.Logging;
using ShopImport.Catalog.Products.Infrastructure;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;

namespace ShopImport.Catalog.Products;

internal class ShopProductsJsonPagingStatefulService(ILogger logger,
    string name,
    ILoaderService<LoadData<ImportRequestOptions>> loader,
    string url,
    IEnumerable<IProductCatalogCategory> catalogCategories,
    IProductItemHandler itemHandler,
    string productPathFormat,
    string categoryPathFormat,
    string sourceName,
    ICategoryPaging<PagingCategoryProducts> categoryPaging,
    IItemSerializer<PagingCategoryProducts> categorySerializer,
    IItemPathFormatter<ICategoryProductItem> productItemPathFormatter,
    ProductServiceOptions<ImportRequestOptions> importProductServiceOptions,
    IKeyHasher keyHasher,
    IServiceStateRepository serviceStateRepository) :
    ProductStatefulService<ImportRequestOptions, PagingCategoryProducts, Infrastructure.Product>(logger,
        loader,
        url,
        catalogCategories,
        itemHandler,
        productPathFormat,
        categoryPathFormat,
        sourceName,
        categoryPaging,
        categorySerializer,
        productItemPathFormatter,
        importProductServiceOptions,
        keyHasher,
        serviceStateRepository)
{
    public override string Name => name;
    
    protected override async Task<(bool success, PagingCategoryProducts?, int? successCount)> TryProcessCategoryPageAsync(string categoryPagePath, int categoryItemId, string categoryPath, int page, CancellationToken stoppingToken)
    {
        var (success, pagingResult, countSuccessItems) = await  base.TryProcessCategoryPageAsync(categoryPagePath, categoryItemId, categoryPath, page, stoppingToken);
        return (success, pagingResult, countSuccessItems);
    }
    
    protected override async Task<(bool success, PagingCategoryProducts? result)> TryGetCategoryFromPathAsync(string dataPath, LoadData<ImportRequestOptions>? requestData, string categoryPath, int page, CancellationToken token)
    {
        var (success, result) = await base.TryGetCategoryFromPathAsync(dataPath, requestData, categoryPath, page, token);
        return (success, result);
    }
}