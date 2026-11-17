using Shop.Interfaces;

namespace ShopImport.Product.CategoryData;

public interface ICategoryData
{
    IShopCategory ShopCategory { get; }

    IShopCategory? ParentCategory { get; }

    string ShopName { get; }

    string ShopUrl { get; }
}