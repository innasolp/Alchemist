using ShopSettings.Interfaces;

namespace Alchemist.Import.Settings.Test.Model;

public class TestCategoryShopImportSettings : TestShopImportSettings
{
    public string CategorySourceUrl { get; set; }

    public override ShopSettingType Type => ShopSettingType.Category;
}
