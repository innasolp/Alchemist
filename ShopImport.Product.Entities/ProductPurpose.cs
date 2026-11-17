using ShopImport.Product.Interfaces;

namespace ShopImport.Product.Entities;

public class ProductPurpose : IProductPurpose
{
    public long ProductId { get; set; }

    public short PurposeTypeId { get; set; }
}
