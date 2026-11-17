using ShopImport.Product.Interfaces;

namespace ShopImport.Product.Entities;

public class PurposeType:IPurposeType
{
    public short Id { get; set; }

    public string Name { get; set; }
}
