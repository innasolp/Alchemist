using Import.Settings.Interfaces;
using ShopImport.LoaderSettings;

namespace Alchemist.BrowserService.Client;

public interface IRateLimiterWebLoaderHostFactory
{
    IRateLimiterWebLoader GetRateLimiterWebLoader(IServiceSettings webLoaderSettings, string host, RateLimiterOptions? rateLimiterOptions = null);
}