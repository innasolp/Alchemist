using Shop.Interfaces;
using ShopImport.Product.Import.Background.Settings;

namespace ShopImport.Product.Import.Background.Models;

internal static class ShopModelExtensions
{
    internal static ProductShopCategoryModel ToProductShopCategoryModel(this IShopCategory c)
    {
        return new ProductShopCategoryModel { Category = c.Category, ItemId = c.ItemId, Path = c.Url };
    }

    internal static async Task<IShopModel?> GetShopModelAsync(this IShopDataService shopDataService,
        IShopImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
    {
        if(shopImportSettings is not ICategoryShopImportSettings && shopImportSettings is not IProductShopImportSettings)
            throw new InvalidOperationException($"Invalid shop settings type {shopImportSettings.GetType().Name}");

         var shop = await shopDataService.GetShopAsync(shopImportSettings, cancellationToken);
         if(shop == null) return null;

        IShopModel shopModel;

        if(shopImportSettings is IProductShopImportSettings productShopImportSettings)
        {
            var productShopModel = shop.ToShopModelCore<ProductShopModel>();
            await productShopModel.InitializeProductShopModelAsync(shopDataService,
                        productShopImportSettings, 
                        cancellationToken);
            shopModel = productShopModel;        
        }
        else
        {
            var categoryShopModel = shop.ToShopModelCore<CategoryShopModel>();            
            shopModel = categoryShopModel;   
        }

        return shopModel;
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

    private static async Task InitializeProductShopModelAsync(
        this IProductShopModel productShopModel,
        IShopDataService shopDataService,
        IProductShopImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
    {
        productShopModel.ProductUrl = shopImportSettings.ProductUrlFormat;
        productShopModel.CategoryUrl = shopImportSettings.CategoryUrlFormat;

        // 1) RootCategories заполняется только категориями из настроек.
        shopImportSettings.RootCategories?.ToList().ForEach(c => productShopModel.RootCategories.Add(
            new ProductShopCategoryModel { Category = c.Url, ItemId = c.CategoryId, Path = c.Url }));

        // 4) Если в БД нет магазина (Id == 0), значит нет и категорий — ждём их появления
        //    из события OnShopCategoryAdded, которое наполнит Categories.
        if (productShopModel.Id == 0)
            return;

        if (productShopModel.RootCategories.Count > 0)
        {
            // 2) Categories заполняется потомками категорий из списка RootCategories.
            foreach (var rootCategory in productShopModel.RootCategories.OfType<ProductShopCategoryModel>())
            {
                var shopCategory = await shopDataService.GetShopCategoryByShopIdAndItemId(
                    productShopModel.Id, rootCategory.ItemId, cancellationToken);

                if (shopCategory == null)
                    continue;

                var descendants = await shopDataService.GetAllCategoryChildren(shopCategory.Id, cancellationToken);

                foreach (var descendant in descendants)
                {
                    if (productShopModel.Categories.OfType<ProductShopCategoryModel>().All(c => c.ItemId != descendant.ItemId))
                        productShopModel.Categories.Add(descendant.ToProductShopCategoryModel());
                }
            }
        }
        else
        {
            // 3) RootCategories пустой — берём все категории магазина, у которых IsParent = false.
            var allShopCategories = await shopDataService.GetShopCategories(productShopModel.Id, cancellationToken);

            foreach (var shopCategory in allShopCategories.Where(c => !c.IsParent))
            {
                if (productShopModel.Categories.OfType<ProductShopCategoryModel>().All(c => c.ItemId != shopCategory.ItemId))
                    productShopModel.Categories.Add(shopCategory.ToProductShopCategoryModel());
            }
        }
    }

    private static async Task<IProductShopModel> CreateProductShopModelAsync(this IShopDataService shopDataService,
        IProductShopImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
    {
        var productShopModel = await shopDataService.CreateShopModelCoreAsync<ProductShopModel>(shopImportSettings, cancellationToken);
        shopImportSettings.RootCategories?.ToList().ForEach(c => productShopModel.RootCategories.Add(
            new ProductShopCategoryModel { Category = c.Url, ItemId = c.CategoryId, Path = c.Url }));
        return productShopModel;
    }

    private static async Task<IShop?> GetShopAsync(this IShopDataService shopDataService,
    IShopImportSettings shopImportSettings,
    CancellationToken cancellationToken = default)
    {
        return shopImportSettings.ShopId > 0
                ? await shopDataService.GetShop(shopImportSettings.ShopId, cancellationToken)
                : await shopDataService.GetShopByName(shopImportSettings.ShopName, cancellationToken)
                ?? await shopDataService.GetShopByUrl(shopImportSettings.ShopUrl, cancellationToken);
    }

    private static T ToShopModelCore<T>(this IShop shop)
        where T : ShopModel, new()
    {
       var shopModel = new T
        {
            Name = shop.Name,
            Url = shop.Url,
            Id = shop.Id
        };

        return shopModel;
    }

    private static async Task<T> CreateShopModelCoreAsync<T>(this IShopDataService shopDataService,
        IShopImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
        where T : ShopModel, new()
    {
        var shop = await shopDataService.CreateShop(new T { Name = shopImportSettings.ShopName,
         Url = shopImportSettings.ShopUrl },
         cancellationToken);

        var shopModel = new T
        {
            Name = shop.Name,
            Url = shop.Url,
            Id = shop.Id
        };

        return await Task.FromResult(shopModel);
    }   

    private static async Task<ICategoryShopModel> CreateCategoryShopModelAsync(this IShopDataService shopDataService,
        ICategoryShopImportSettings shopImportSettings,
        CancellationToken cancellationToken = default)
    {
        var categoryShopModel = await shopDataService.CreateShopModelCoreAsync<CategoryShopModel>(shopImportSettings, cancellationToken);
        return categoryShopModel;
    }
}