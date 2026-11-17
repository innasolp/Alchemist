using ShopImport.Product.Interfaces;

namespace ShopImport.Product.Entities;

public class PurposeComponentGroup : IPurposeComponentGroup
{
    public short ComponentGroupId { get; set; }
    public short PurposeTypeId { get; set; }
    public string? Comment { get; set; }
}
