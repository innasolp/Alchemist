using Import.Catalog.Product.Interfaces;
using Import.Catalog.Product.Service;
using Import.Factory.Interfaces;
using Import.Settings.Interfaces;

namespace ShopImport.Catalog.Products.Infrastructure;

internal class SimpleProductItemPathFormatter : ProductItemPathFormatter<ICategoryProductItem>
{
    public override string PrepareItemPath(string itemPath)
    {
        return itemPath;
    }
}

internal class SimpleProductItemPathFormatterFactory : IFactory<IItemPathFormatter<ICategoryProductItem>>
{
    public IItemPathFormatter<ICategoryProductItem> Create(IImportSettingsProvider importSettingsProvider, IImportSettings importSettings) 
        => new SimpleProductItemPathFormatter();

    public Type GetServiceType() => typeof(SimpleProductItemPathFormatter);
}