namespace Alchemist.Product.Import.Background.Settings;

public interface ICategoryShopImportSettings : IShopImportSettings
{
    string CategorySourceUrl { get; set; }
}