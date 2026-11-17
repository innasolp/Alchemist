using Import.Catalog.Product.Service;

namespace ShopImport.Catalog.Products.Infrastructure;

public class ProductJsonServiceOptions : ProductServiceOptions
{
    public JsonSettings CategoryJsonSettings { get; set; }
}