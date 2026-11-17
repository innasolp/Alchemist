using ShopImport.Product.Interfaces;

namespace ShopImport.Product.Entities;

public class Country : ICountry
{
    public short Id { get; set; }

    public string Name { get; set; }

    public string? Transcript { get; set; }
}