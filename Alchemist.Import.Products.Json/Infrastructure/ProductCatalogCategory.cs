
using Import.Catalog.Product.Interfaces;

namespace ShopImport.Catalog.Products.Infrastructure;

internal class ProductCatalogCategory : IProductCatalogCategory
{
    public string Category { get; set; }

    public int ItemId { get; set; }

    public string Path { get; set; }
}
