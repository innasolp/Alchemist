using Import.Settings.Interfaces;
using ShopSettings.Interfaces;

namespace Alchemist.Product.Import.Background.Settings;

public interface IShopImportSettings : IImportSettings, IShopSettings
{
    public bool IsAggregate { get; set; }

    string ShopName { get; set; }

    string ShopUrl { get; set; }
}