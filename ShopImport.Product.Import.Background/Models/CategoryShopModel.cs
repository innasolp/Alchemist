using Import.Catalog.Product.Interfaces;
using Import.Settings.Interfaces;

namespace ShopImport.Product.Import.Background.Models;

interface ICategoryShopSource : IImportSource
{
}

interface ICategoryShopModel : IShopModel, ICategoryShopSource { }

internal class CategoryShopModel : ShopModel, ICategoryShopModel
{
    public string CategorySourceUrl { get; set; }

    protected override ShopModelType Type => ShopModelType.Category;

    protected CategoryShopModel CopyCore()
    {
        return new CategoryShopModel
        {
            Id = Id,
            Caption = Caption,
            Name = Name,
            CategorySourceUrl = CategorySourceUrl,
            Url = Url,
        };
    }
    protected override IEnumerable<IShopModel> Split()
    {
        foreach (var rootCategory in RootCategories)
            yield return CreateByCategory(rootCategory);
    }

    protected override IShopModel AddSourceItem(IProductCatalogCategory shopCategory)
    {
        if (shopCategory is ProductShopCategoryModel productShopCategoryModel)
        {
            RootCategories.Add(productShopCategoryModel);
            return CreateByCategory(productShopCategoryModel);
        }

        throw new InvalidOperationException($"Unknown type of category: '{shopCategory?.GetType().ToString() ?? "null"}'.");
    }

    private CategoryShopModel CreateByCategory(ProductShopCategoryModel shopCategory)
    {
        var copy = CopyCore();
        copy.Name += $"_{shopCategory.Category}";
        copy.RootCategories.Add(shopCategory);
        return copy;
    }
}
