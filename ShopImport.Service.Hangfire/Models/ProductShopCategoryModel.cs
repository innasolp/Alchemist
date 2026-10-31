using Import.Catalog.Product.Interfaces;

namespace ShopImport.Service.Hangfire.Models;

internal class ProductShopCategoryModel : IProductCatalogCategory
{
    public string Category { get ; set; }

    public int ItemId { get; set; }

    public string Path { get; set; }
}