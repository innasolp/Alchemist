using Import.Catalog.Product.Interfaces;

namespace ShopImport.Product.Import.Background.Settings;

public interface ICategoryUrl
{
    int CategoryId { get; set; }

    string Url { get; set; }
}

public interface IProductShopImportSettings : IShopImportSettings
{
    string? ProductUrlFormat { get; set; }

    PathFormatType ProductUrlFormatType { get; set; }

    string? CategoryUrlFormat { get; set; }

    PathFormatType CategoryUrlFormatType { get; set; }

    int? PageProductCount { get; set; }

    IEnumerable<ICategoryUrl>? RootCategories { get; set; }
}