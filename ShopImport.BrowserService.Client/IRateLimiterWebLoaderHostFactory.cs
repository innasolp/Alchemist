using Import.Settings.Interfaces;

namespace ShopImport.BrowserService.Client;

public interface IRateLimiterWebLoaderHostFactory
{
    IRateLimiterWebLoader GetRateLimiterWebLoader(IServiceSettings webLoaderSettings, string host, RateLimiterOptions? rateLimiterOptions = null);
}