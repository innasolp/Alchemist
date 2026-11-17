using ShopImport.Import.Settings.Test.Model;
using Import.Settings.Interfaces;
using ShopSettings.Interfaces;

namespace ShopImport.Import.Settings.JsonAdapter.Tests;

public static class ShopSettingsAsserts
{
    public static void AssertBrowserWebLoaderShopSettings<T>(IImportSettings shopSettings)
        where T : class, IServiceSettings, IShopSettings
    {
        Assert.NotNull(shopSettings.GetWebLoader<T>());
        Assert.NotNull(shopSettings.GetRequestHeaders<object>());
        Assert.NotNull(shopSettings.GetBrowserDataLoader<T>());
        Assert.NotNull(shopSettings.GetBrowserLauncher<T>());
        Assert.NotNull(shopSettings.GetImportService<T>());
    }

    public static void AssertHttpRequestLoaderShopSettings<T>(IImportSettings shopSettings)
         where T : class, IServiceSettings, IShopSettings
    {
        Assert.NotNull(shopSettings.GetWebLoader<T>());
        Assert.Null(shopSettings.GetRequestHeaders<object>());
        Assert.Null(shopSettings.GetBrowserDataLoader<T>());
        Assert.Null(shopSettings.GetBrowserLauncher<T>());
        Assert.NotNull(shopSettings.GetImportService<T>());
    }
}