using Import.Settings.Interfaces;
using ShopSettings.Interfaces;

namespace ShopImport.Product.Import.Background.Settings;

public interface IShopImportSettings : IImportSettings, IShopSettings
{
    bool IsAggregate { get; set; }

    string ShopName { get; set; }

    string ShopUrl { get; set; }
}