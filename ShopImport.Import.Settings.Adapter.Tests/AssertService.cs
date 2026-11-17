using ShopImport.Import.Settings.Test.Model;
using Import.Settings.Interfaces;
using ShopSettings.Interfaces;

namespace ShopImport.Import.Settings.DataAdapter.Tests;

internal static class AssertService
{
    internal static void Exists(IEnumerable<IShopSettings> sourceServices, IImportSettings shopImportSettings, string serviceName)
    {
        if (sourceServices.Any(s => s.Name == serviceName))
            Assert.NotNull(shopImportSettings.GetService<TestImportServiceSettings>(serviceName));
        else
            Assert.Null(shopImportSettings.GetService<TestImportServiceSettings>(serviceName));
    }

    internal static void PrimaryServicesExist(IEnumerable<IShopSettings> sourceServices, IImportSettings shopImportSettings)
    {
        Exists(sourceServices, shopImportSettings, "ImportService");
        Exists(sourceServices, shopImportSettings, "RequestHeaders");
        Exists(sourceServices, shopImportSettings, "BrowserDataLoader");
        Exists(sourceServices, shopImportSettings, "WebLoader");
        Exists(sourceServices, shopImportSettings, "BrowserLauncher");
    }
}
