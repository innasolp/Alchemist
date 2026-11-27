using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using Import.Factory.Interfaces;
using Import.Settings.Interfaces;

namespace ShopImport.Catalog.Products.Infrastructure;

internal class UriProductItemPathFormatter : ProductItemPathFormatter<ICategoryProductItem>
{
    public override string PrepareItemPath(string itemPath)
    {
        return Uri.EscapeDataString(itemPath);
    }
}

internal class UriProductItemPathFormatterFactory : IFactory<IItemPathFormatter<ICategoryProductItem>>
{
    public IItemPathFormatter<ICategoryProductItem> Create(IImportSettingsProvider importSettingsProvider, IImportSettings importSettings) 
        => new UriProductItemPathFormatter();

    public Type GetServiceType() => typeof(UriProductItemPathFormatter);
}