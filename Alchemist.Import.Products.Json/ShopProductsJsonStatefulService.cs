using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using Import.Catalog.Product.Service.Stateful;
using Import.Interfaces;
using Import.KeyHash;
using Import.ServiceState;
using Microsoft.Extensions.Logging;
using ShopImport.Catalog.Products.Infrastructure;
using System.Web;

namespace ShopImport.Catalog.Products;

internal class ShopProductsJsonStatefulService(ILogger logger, 
    string name,
    ILoaderService loader, 
    string url, 
    IEnumerable<IProductCatalogCategory> catalogCategories, 
    IProductItemHandler itemHandler, 
    string productPathFormat, 
    string categoryPathFormat, 
    string sourceName, 
    ICategoryPaging<CategoryProducts> categoryPaging,
    IItemSerializer<CategoryProducts> categorySerializer, 
    ProductServiceOptions importProductServiceOptions, 
    IKeyHasher keyHasher,
    IServiceStateRepository serviceStateRepository) : 
    ProductStatefulService<CategoryProducts, Infrastructure.Product>(logger, 
        loader, 
        url, 
        catalogCategories, 
        itemHandler, 
        productPathFormat, 
        categoryPathFormat,
        sourceName,
        categoryPaging,
        categorySerializer,
        importProductServiceOptions,
        keyHasher,
        serviceStateRepository)
{
    public override string Name => name;

    protected override string PreparePath(string path) => HttpUtility.UrlEncode(path);
}