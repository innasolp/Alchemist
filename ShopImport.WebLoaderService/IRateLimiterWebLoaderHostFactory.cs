using Import.Settings.Interfaces;

namespace ShopImport.WebLoaderService;

public interface IRateLimiterWebLoaderHostFactory
{
    IRateLimiterWebLoader GetRateLimiterWebLoader(IImportSettingsProvider importSettingsProvider,
     IImportSettings importSettings, string host, RateLimiterOptions? rateLimiterOptions = null);
}