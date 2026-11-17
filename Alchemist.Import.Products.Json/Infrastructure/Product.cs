using Import.Catalog.Product.Interfaces;

namespace ShopImport.Catalog.Products.Infrastructure;

public class Product : IProductItem
{
    public string Name { get; set; } = string.Empty;
    public string ItemId { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public double Price { get; set; }
    public string Path { get; set; } = string.Empty;
    public string AbsolutePath { get; set; } = string.Empty;
    public int CategoryId { get; set; }
}