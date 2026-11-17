using Import.Catalog.Product.Interfaces;
using Import.Service.Infrastructure;
using Import.Settings.Interfaces;
using Shop.Interfaces;
using System.ComponentModel;

namespace ShopImport.Product.Import.Background.Models;

enum ShopModelType
{
    Product = 1,
    Category = 2
}

interface IShopModel :
    IImportIdentificableSource,
    ISplittableImportSource,
    ISplittableImportSource<IShopModel>,
    ISourceItemCollection<IShopModel, IProductCatalogCategory>
{
    IList<IProductCatalogCategory> RootCategories { get; }

    ShopModelType Type { get; }
}

internal abstract class ShopModel : IShopModel, IShop
{
    public override string ToString()
    {
        return Name;
    }

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? Caption { get; set; }

    public List<IProductCatalogCategory> RootCategories { get; } = [];

    IList<IProductCatalogCategory> IShopModel.RootCategories => RootCategories;

    protected abstract ShopModelType Type { get; }

    ShopModelType IShopModel.Type => Type;

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged(string prop)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }

    protected abstract IEnumerable<IShopModel> Split();

    protected abstract IShopModel AddSourceItem(IProductCatalogCategory item);

    IShopModel ISourceItemCollection<IShopModel, IProductCatalogCategory>.AddSourceItem(IProductCatalogCategory item)
    {
        return AddSourceItem(item);
    }

    IEnumerable<IImportSource> ISplittableImportSource.Split()
    {
        return Split();
    }

    IEnumerable<IShopModel> ISplittableImportSource<IShopModel>.Split()
    {
        return Split();
    }
}