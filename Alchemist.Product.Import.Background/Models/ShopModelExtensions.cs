using Import.Catalog.Product.Interfaces;
using Shop.Interfaces;
using ShopSettings.Interfaces;
using Import.Settings.Interfaces;
using Alchemist.Product.Import.Background.Settings;
using System.Text.Json;

namespace Alchemist.Product.Import.Background.Models;

public static class ShopModelExtensions
{
    internal static IProductCatalogCategory ToProductShopCategoryModel(this IShopCategory c)
    {
        return new ProductShopCategoryModel { Category = c.Category, ItemId = c.ItemId, Path = c.Url };
    }

    private static Exception? GetAggregateException(IEnumerable<Exception?> exceptions)
    {
        return exceptions.Any(e => e != null)
        ? new AggregateException(exceptions.Where(ex => ex is not null))
        : null;
    }

    internal static T? ToImportSettings<T>(this IShopSettings shopSettings)//, params JsonConverter[] jsonConverters)
    where T : IImportSettings
    {
        var model = shopSettings.JsonValue != null
            ? JsonSerializer.Deserialize<T>(shopSettings.JsonValue.ToString())//, option)
            : default;
        return model;
    }

    internal static async Task<IShopModel?> GetShopModelAsync(this IShopDataService shopDataService,
        IImportSettingsProvider importSettingsProvider,
        IImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
    {
        return importSettingsProvider.TryGet<ProductShopImportSettings>(shopImportSettings, out var productShopImportSettings, out var productShopImportSettingsException)
           && !string.IsNullOrEmpty(productShopImportSettings.ProductUrlFormat)
            ? await shopDataService.GetProductShopModelAsync(productShopImportSettings, cancellationToken: cancellationToken)
            : importSettingsProvider.TryGet<CategoryShopImportSettings>(shopImportSettings, out var categoryShopImportSettings, out var categoryShopImportSettingsException)
           && !string.IsNullOrEmpty(categoryShopImportSettings.CategorySourceUrl)
             ? (IShopModel)await shopDataService.GetCategoryShopModelAsync(categoryShopImportSettings, cancellationToken: cancellationToken)
             : throw new InvalidOperationException($"Invalid shop settings type {shopImportSettings.GetType().Name}"
                         , GetAggregateException([productShopImportSettingsException, categoryShopImportSettingsException]));
    }

    internal static async Task<IShopModel> CreateShopModelAsync(this IShopDataService shopDataService,
       IImportSettingsProvider importSettingsProvider,
        IImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
    {
        return importSettingsProvider.TryGet<ProductShopImportSettings>(shopImportSettings, out var productShopImportSettings, out var productShopImportSettingsException)
           && !string.IsNullOrEmpty(productShopImportSettings.ProductUrlFormat)
            ? await shopDataService.CreateProductShopModelAsync(productShopImportSettings, cancellationToken: cancellationToken)
            : importSettingsProvider.TryGet<CategoryShopImportSettings>(shopImportSettings, out var categoryShopImportSettings, out var categoryShopImportSettingsException)
           && !string.IsNullOrEmpty(categoryShopImportSettings.CategorySourceUrl)
              ? await shopDataService.CreateCategoryShopModelAsync(categoryShopImportSettings, cancellationToken: cancellationToken)
              : throw new InvalidOperationException($"Invalid shop settings type {shopImportSettings.GetType().Name}"
                     , GetAggregateException([productShopImportSettingsException, categoryShopImportSettingsException]));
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
            if (shopImportSettings.RootCategories?.Count() > 0)
            {
                var shopCategories = new List<IShopCategory>();

                foreach (var c in shopImportSettings.RootCategories)
                {
                    var shopCategory = await shopDataService.GetShopCategoryByShopIdAndItemId(productShopModel.Id, c.Item, cancellationToken);
                    if (shopCategory != null)
                    {
                        var children = await shopDataService.GetAllCategoryChildren(shopCategory.Id, cancellationToken);
                        if (children.Count != 0)
                        {
                            var children2 = new List<IShopCategory>(children);
                            shopCategories.AddRange(children.Where(child => !children2.Any(c2 => c2.ParentId == child.Id)));
                        }
                        else
                            shopCategories.Add(shopCategory);
                    }
                }

                if (shopCategories.Count > 0)
                    shopCategories?.ForEach(c => productShopModel.Categories.TryAdd(c.ToProductShopCategoryModel()));
                //todo
                else
                    shopImportSettings.RootCategories.ToList().ForEach(c => productShopModel.RootCategories.Add(new ProductShopCategoryModel { Category = c.Url, ItemId = c.Item, Path = c.Url }));
            }
            else
            {
                var allShopCategories = await shopDataService.GetShopCategories(productShopModel.Id, cancellationToken);
                var categories2 = new List<IShopCategory>(allShopCategories);
                var lastShopCategories = allShopCategories.Where(c => !categories2.Any(c2 => c2.ParentId == c.Id)).ToList();
                lastShopCategories.ForEach(c => productShopModel.Categories.TryAdd(c.ToProductShopCategoryModel()));
            }
        }
        else
            shopImportSettings.RootCategories?.ToList().ForEach(c => productShopModel.Categories.TryAdd(new ProductShopCategoryModel { Category = c.Url, ItemId = c.Item, Path = c.Url }));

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