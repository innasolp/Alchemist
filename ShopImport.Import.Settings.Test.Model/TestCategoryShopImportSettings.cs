using ShopSettings.Interfaces;

namespace ShopImport.Import.Settings.Test.Model;

public class TestCategoryShopImportSettings : TestShopImportSettings
{
    public string CategorySourceUrl { get; set; }

    public override ShopSettingType Type => ShopSettingType.Category;
}
