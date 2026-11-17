namespace ShopImport.Product.Data;

public partial class Shop
{
    public string Name { get; set; } = null!;

    public string Url { get; set; }

    public int Id { get; set; }
    public string? Caption { get; set; }

    public DateTime AddedTs { get; set; }

    public DateTime? UpdatedTs { get; set; }

}
