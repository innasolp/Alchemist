
using ShopImport.Product.Interfaces;

namespace ShopImport.Product.Entities;

public class ProductComponent:IProductComponent
{
    public long ProductId { get; set; }
    public int ComponentId { get; set; }
    public short SequalNumber { get; set; }
}
