using Import.Catalog.Product.Interfaces;

namespace ShopImport.Product.Import.Background.Models;

internal class ProductShopCategoryModel : IProductCatalogCategory
{
    public string Category { get; set; }

    public int ItemId { get; set; }

    public string Path { get; set; }
}