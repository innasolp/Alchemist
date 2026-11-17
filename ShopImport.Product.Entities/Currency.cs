using ShopImport.Product.Interfaces;

namespace ShopImport.Product.Entities;

public class Currency:ICurrency
{
    public short Id { get; set; }
    public short? Code { get; set; }
    public string Name { get; set; }
    public string? FullName { get; set; }
}
