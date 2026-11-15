using Import.Settings.Interfaces;

namespace Alchemist.Product.Import.Background.Settings;

public interface IShopImportSettings : IImportSettings
{
    public bool IsAggregate { get; set; }

    string ShopName { get; set; }

    string ShopUrl { get; set; }
}