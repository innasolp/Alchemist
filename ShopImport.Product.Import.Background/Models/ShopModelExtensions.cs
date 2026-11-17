using Import.Catalog.Product.Interfaces;
using Shop.Interfaces;
using ShopSettings.Interfaces;
using ShopImport.Product.Import.Background.Settings;

namespace ShopImport.Product.Import.Background.Models;

internal static class ShopModelExtensions
{
    internal static IProductCatalogCategory ToProductShopCategoryModel(this IShopCategory c)
    {
        return new ProductShopCategoryModel { Category = c.Category, ItemId = c.ItemId, Path = c.Url };
    }

    internal static async Task<IShopModel?> GetShopModelAsync(this IShopDataService shopDataService,
        IShopImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
    {
        return shopImportSettings switch
        {
            IProductShopImportSettings productShopImportSettings => await shopDataService.GetProductShopModelAsync(productShopImportSettings, cancellationToken: cancellationToken),
            ICategoryShopImportSettings categoryShopImportSettings => await shopDataService.GetCategoryShopModelAsync(categoryShopImportSettings, cancellationToken: cancellationToken),
            _ => throw new InvalidOperationException($"Invalid shop settings type {shopImportSettings.GetType().Name}")
        };
    }
    internal static async Task<IShopModel> CreateShopModelAsync(this IShopDataService shopDataService,
        IShopImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
    {
        return shopImportSettings is IProductShopImportSettings productShopImportSettings
            ? await shopDataService.CreateProductShopModelAsync(productShopImportSettings, cancellationToken: cancellationToken)
            : shopImportSettings is ICategoryShopImportSettings categoryShopImportSettings
              ? await shopDataService.CreateCategoryShopModelAsync(categoryShopImportSettings, cancellationToken: cancellationToken)
              : throw new InvalidOperationException($"Invalid shop settings type {shopImportSettings.GetType().Name}");
    }

    private static async Task<IProductShopModel?> GetProductShopModelAsync(this IShopDataService shopDataService,
        IProductShopImportSettings shopImportSettings,
                CancellationToken cancellationToken = default)
    {
        var productShopModel = await shopDataService.GetShopModelCoreAsync<ProductShopModel>(shopImportSettings, cancellationToken);

        if (productShopModel == null) return null;

        productShopModel.ProductUrl = shopImportSettings.ProductUrlFormat;
        productShopModel.CategoryUrl = shopImportSettings.CategoryUrlFormat;

        if (productShopModel.Id != 0)
        {
            if (shopImportSettings.RootCategories?.Any() == true)
            {
                var shopCategories = new List<IShopCategory>();

                foreach (var c in shopImportSettings.RootCategories)
                {
                    var shopCategory = await shopDataService.GetShopCategoryByShopIdAndItemId(productShopModel.Id, c.CategoryId, cancellationToken);
                    if (shopCategory != null)
                    {
                        var children = await shopDataService.GetAllCategoryChildren(shopCategory.Id, cancellationToken);
                        if (children.Count != 0)
                        {
                            // Leaf detection: keep children whose Id is not referenced as ParentId by any other child.
                            var parentIds = new HashSet<int?>(children.Select(c2 => c2.ParentId));
                            shopCategories.AddRange(children.Where(child => !parentIds.Contains(child.Id)));
                        }
                        else
                            shopCategories.Add(shopCategory);
                    }
                }

                if (shopCategories.Count > 0)
                    shopCategories.ForEach(c => productShopModel.Categories.TryAdd(c.ToProductShopCategoryModel()));
                else
                    shopImportSettings.RootCategories.ToList().ForEach(c => productShopModel.RootCategories.Add(new ProductShopCategoryModel { Category = c.Url, ItemId = c.CategoryId, Path = c.Url }));
            }
            else
            {
                var allShopCategories = await shopDataService.GetShopCategories(productShopModel.Id, cancellationToken);
                // Leaf detection: keep categories whose Id is not referenced as ParentId by any other category.
                var allParentIds = new HashSet<int?>(allShopCategories.Select(c2 => c2.ParentId));
                var lastShopCategories = allShopCategories.Where(c => !allParentIds.Contains(c.Id)).ToList();
                lastShopCategories.ForEach(c => productShopModel.Categories.TryAdd(c.ToProductShopCategoryModel()));
            }
        }
        else
            shopImportSettings.RootCategories?.ToList().ForEach(c => productShopModel.Categories.TryAdd(new ProductShopCategoryModel { Category = c.Url, ItemId = c.CategoryId, Path = c.Url }));

        return productShopModel;
    }

    private static async Task<IProductShopModel> CreateProductShopModelAsync(this IShopDataService shopDataService,
        IProductShopImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
    {
        return await shopDataService.CreateShopModelCoreAsync<ProductShopModel>(shopImportSettings, cancellationToken);
    }

    private static async Task<T?> GetShopModelCoreAsync<T>(this IShopDataService shopDataService,
    IShopImportSettings shopImportSettings,
    CancellationToken cancellationToken = default)
        where T : ShopModel, new()
    {
        var shopId = shopImportSettings is IShopSettings shopSettings ? shopSettings.Id : 0;

        var shop = shopId > 0
                ? await shopDataService.GetShop(shopId, cancellationToken)
                : await shopDataService.GetShopByName(shopImportSettings.ShopName, cancellationToken)
                ?? await shopDataService.GetShopByUrl(shopImportSettings.ShopUrl, cancellationToken);

        if (shop == null) return null;

        var shopModel = new T
        {
            Name = shop.Name,
            Url = shop.Url,
            Id = shop.Id
        };

        return await Task.FromResult(shopModel);
    }

    private static async Task<T> CreateShopModelCoreAsync<T>(this IShopDataService shopDataService,
        IShopImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
        where T : ShopModel, new()
    {
        var shop = await shopDataService.CreateShop(new T { Name = shopImportSettings.ShopName, Url = shopImportSettings.ShopUrl },
         cancellationToken);

        var shopModel = new T
        {
            Name = shop.Name,
            Url = shop.Url,
            Id = shop.Id
        };

        return await Task.FromResult(shopModel);
    }

    private static async Task<ICategoryShopModel?> GetCategoryShopModelAsync(this IShopDataService shopDataService,
        ICategoryShopImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
    {
        var categoryShopModel = await shopDataService.GetShopModelCoreAsync<CategoryShopModel>(shopImportSettings, cancellationToken);

        if (categoryShopModel == null) return null;
        categoryShopModel.CategorySourceUrl = shopImportSettings.CategorySourceUrl;

        return categoryShopModel;
    }

    private static async Task<ICategoryShopModel> CreateCategoryShopModelAsync(this IShopDataService shopDataService,
        ICategoryShopImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
    {
        var categoryShopModel = await shopDataService.CreateShopModelCoreAsync<CategoryShopModel>(shopImportSettings, cancellationToken);

        categoryShopModel.CategorySourceUrl = shopImportSettings.CategorySourceUrl;

        return categoryShopModel;
    }
}