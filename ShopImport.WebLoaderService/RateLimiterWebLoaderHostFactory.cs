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

        var key = (host, webLoaderFactory);

        lock (_creationLock)
        {
            if (_hostWebLoaders.TryGetValue(key, out var cachedWebLoader))
            {
                // The reference is taken while the factory lock is held. Otherwise the last owner
                // could dispose the cached loader after it is returned and before the caller takes a reference.
                if (cachedWebLoader.TryIncrementRef())
                {
                    if (rateLimiterOptions != null)
                        cachedWebLoader.UpdateLimiterOptionsIfNeed(rateLimiterOptions);

                    return cachedWebLoader;
                }

                _hostWebLoaders.TryRemove(key, out _);
            }

            var ratelimiterWebLoader = CreateRateLimiterWebLoader(key, webLoaderFactory, rateLimiterOptions);

            _hostWebLoaders[key] = ratelimiterWebLoader;
            ratelimiterWebLoader.IncrementRef();

            return ratelimiterWebLoader;
        }
    }

    private RatelimiterWebLoader CreateRateLimiterWebLoader((string, IWebLoaderFactory) key,
        IWebLoaderFactory webLoaderFactory,
        RateLimiterOptions? rateLimiterOptions)
    {
        var ratelimiterWebLoader = new RatelimiterWebLoader(webLoaderFactory.CreateWebLoader(), rateLimiterOptions);

        // Subscribed once per created instance: every GetRateLimiterWebLoader call would add one more handler.
        ratelimiterWebLoader.Disposed += async (_, _) =>
        {
            lock (_creationLock)
            {
                // A newer loader may already be cached for the same host, so remove only this instance.
                _hostWebLoaders.TryRemove(new KeyValuePair<(string, IWebLoaderFactory), IRateLimiterWebLoader>(key, ratelimiterWebLoader));
            }
            await ValueTask.CompletedTask;
        };

        return ratelimiterWebLoader;
    }
}