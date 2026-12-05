using ShopSettings.Interfaces;

namespace ShopImport.Product.Import.Background.Settings;

public class CategoryShopImportSettings : ShopImportSettings, ICategoryShopImportSettings
{
    public override ShopSettingType ShopSettingType => ShopSettingType.Category;
}