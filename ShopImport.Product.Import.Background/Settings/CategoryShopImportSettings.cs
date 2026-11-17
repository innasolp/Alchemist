using ShopSettings.Interfaces;

namespace ShopImport.Product.Import.Background.Settings;

public class CategoryShopImportSettings : ShopImportSettings, ICategoryShopImportSettings
{
    public string CategorySourceUrl { get; set; }

    public override ShopSettingType ShopSettingType => ShopSettingType.Category;
}