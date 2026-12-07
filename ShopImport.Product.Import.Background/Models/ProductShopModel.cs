using Import.Catalog.Product.Interfaces;
using Import.Settings.Interfaces;
using System.Collections;

namespace ShopImport.Product.Import.Background.Models;

interface IProductShopSource : IImportSource
{
    IList Categories { get; }
}

interface IProductShopModel : IShopModel, IProductShopSource
{
    string ProductUrl { get; set; }

    string CategoryUrl { get; set; }
}

internal class ProductShopModel : ShopModel, IProductShopModel
{
    public string ProductUrl { get; set; }

    public string CategoryUrl { get; set; }

    public List<ProductShopCategoryModel> Categories { get; } = [];

    public int? PageProductCount { get; set; }

    IList IProductShopSource.Categories => Categories;

    protected override ShopModelType Type => ShopModelType.Product;

    protected ProductShopModel CopyCore()
    {
        return new ProductShopModel
        {
            Name = Name,
            Caption = Caption,
            CategoryUrl = CategoryUrl,
            PageProductCount = PageProductCount,
            Id = Id,
            ProductUrl = ProductUrl,
            Url = Url
        };
    }

    protected override IEnumerable<IShopModel> Split()
    {
        foreach (var shopCategory in Categories)
        {
            yield return CreateByCategory(shopCategory);
        }
    }

    protected override IShopModel AddSourceItem(IProductCatalogCategory shopCategory)
    {
        if (shopCategory is ProductShopCategoryModel productShopCategoryModel)
        {
            Categories.Add(productShopCategoryModel);
            return CreateByCategory(productShopCategoryModel);
        }

        throw new InvalidOperationException($"Unknown type of category: '{shopCategory?.GetType().ToString() ?? "null"}'.");
    }

    private ProductShopModel CreateByCategory(ProductShopCategoryModel shopCategory)
    {
        var copy = CopyCore();
        copy.Name += $"_{shopCategory.Category} {shopCategory.Path.Replace("/", "_")}";
        copy.Categories.Add(shopCategory);
        return copy;
    }
}