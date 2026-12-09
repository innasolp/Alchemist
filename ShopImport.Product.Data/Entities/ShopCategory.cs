namespace ShopImport.Product.Data;

public partial class ShopCategory
{
    public int ShopId { get; set; }

    public string Category { get; set; } = null!;

    public int Id { get; set; }

    public int? ParentId { get; set; }

    public int ItemId { get; set; }

    public DateTime AddedTs { get; set; }

    public DateTime? UpdatedTs { get; set; }

    public string? Url { get; set; }

    public string Path { get; set; } = "";
    
    public bool IsParent { get; set; } = false;
}
