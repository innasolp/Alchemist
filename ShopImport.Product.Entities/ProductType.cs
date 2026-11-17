using ShopImport.Product.Interfaces;

namespace ShopImport.Product.Entities;

public class ProductType:IProductType
{
    public short Id { get; set; }

    public string Name { get; set; }
}
