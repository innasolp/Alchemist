using Import.Factory.Interfaces;
using Import.Settings.Interfaces;
using System.Collections.Concurrent;
using WebLoader.Interfaces;

namespace ShopImport.WebLoaderService;

internal class RateLimiterWebLoaderHostFactory(IEnumerable<IWebLoaderFactory> webLoaderFactories) : IRateLimiterWebLoaderHostFactory
{
    private readonly IEnumerable<IWebLoaderFactory> _webLoaderFactories = webLoaderFactories;

    private readonly ConcurrentDictionary<(string, IWebLoaderFactory), IRateLimiterWebLoader> _hostWebLoaders = [];
    private readonly object _creationLock = new();

    public const string WebLoader = "WebLoader";

    public IRateLimiterWebLoader GetRateLimiterWebLoader(IImportSettingsProvider importSettingsProvider,
     IImportSettings importSettings, string host, RateLimiterOptions? rateLimiterOptions = null)
    {
       if(!importSettingsProvider.TryGetServiceSettings(importSettings, WebLoader, out var webLoaderSettings )
        || webLoaderSettings is null || string.IsNullOrEmpty(webLoaderSettings.ImplementationTypeName))
            throw new InvalidOperationException("No settings {WebLoader} provided.");
            
        if(!_webLoaderFactories.TryGetFactoryByTypeName(webLoaderSettings.ImplementationTypeName, out var webLoaderFactory)
        || webLoaderFactory==null)
             throw new InvalidDataException($"Web Loader Factory with name '{webLoaderSettings?.ImplementationTypeName}' wasn't found");    

        lock (_creationLock)
        {
            if (!_hostWebLoaders.TryGetValue((host, webLoaderFactory), out var ratelimiterWebLoader))
            {
                var webloader = webLoaderFactory.CreateWebLoader();
                ratelimiterWebLoader = new RatelimiterWebLoader(webloader, rateLimiterOptions);
                if (!_hostWebLoaders.TryAdd((host, webLoaderFactory), ratelimiterWebLoader))
                    _hostWebLoaders.TryGetValue((host, webLoaderFactory), out ratelimiterWebLoader);
            }
            else if (rateLimiterOptions != null)
                ratelimiterWebLoader.UpdateLimiterOptionsIfNeed(rateLimiterOptions);

            if (!ratelimiterWebLoader!.TryIncrementRef())
            {
                _hostWebLoaders.TryRemove((host, webLoaderFactory), out _);
                var webloader = webLoaderFactory.CreateWebLoader();
                ratelimiterWebLoader = new RatelimiterWebLoader(webloader, rateLimiterOptions);
                _hostWebLoaders[(host, webLoaderFactory)] = ratelimiterWebLoader;
                ratelimiterWebLoader.IncrementRef();
            }

            ratelimiterWebLoader.Disposed += async (_, _) =>
            {
                lock (_creationLock)
                {
                    _hostWebLoaders.TryRemove((host, webLoaderFactory), out _);
                }
                await ValueTask.CompletedTask;
            };

            return ratelimiterWebLoader!;
        }
    }
}