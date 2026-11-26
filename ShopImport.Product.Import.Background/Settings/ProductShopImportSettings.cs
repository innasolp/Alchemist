using Import.Catalog.Product.Interfaces;
using ShopSettings.Interfaces;
using System.Text.Json.Serialization;

namespace ShopImport.Product.Import.Background.Settings;

public class CategoryUrl : ICategoryUrl
{
    [JsonPropertyName("ItemId")]
    public int CategoryId { get; set; }

    [JsonPropertyName("Path")]
    public string Url { get; set; }
}

public class ProductShopImportSettings : ShopImportSettings, IProductShopImportSettings
{
    [JsonPropertyName("ProductPathFormat")]
    public string? ProductUrlFormat { get; set; }

    [JsonPropertyName("CategoryPathFormat")]
    public string? CategoryUrlFormat { get; set; }

    public int? PageProductCount { get; set; }

    [JsonPropertyName("CatalogCategories")]
    public CategoryUrl[]? RootCategories { get; set; } = [];

    public override ShopSettingType ShopSettingType => ShopSettingType.Product;

    public PathFormatType ProductUrlFormatType { get; set; }
    public PathFormatType CategoryUrlFormatType { get; set; }
    IEnumerable<ICategoryUrl>? IProductShopImportSettings.RootCategories { get => RootCategories; set => RootCategories = (CategoryUrl[])value; }
}