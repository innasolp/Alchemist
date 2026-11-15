using ShopSettings.Interfaces;

namespace Alchemist.Import.Settings.Test.Model;

public class TestProductShopImportSettings : TestShopImportSettings
{
    public class TestCategoryUrl
    {
        public int Item { get; set; }
        public string Url { get; set; }
    }

    public string? ProductUrlFormat { get; set; }

    public string? CategoryUrlFormat { get; set; }

    public int? PageProductCount { get; set; }

    public TestCategoryUrl[]? RootCategories { get; set; } = [];

    public override ShopSettingType Type => ShopSettingType.Product;

    public string? ProductHttpMethod { get; set; }
    public string? CategoryHttpMethod { get; set; }
}