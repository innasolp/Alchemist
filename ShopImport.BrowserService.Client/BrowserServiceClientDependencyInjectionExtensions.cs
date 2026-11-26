using Import.Factory.Interfaces;
using Import.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using WebLoader.Interfaces;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;

namespace ShopImport.BrowserService.Client;

public static class BrowserServiceClientDependencyInjectionExtensions
{
    public static IServiceCollection AddBrowserServiceClientFactory<TWebLoaderFactory>(this IServiceCollection services, string hostKey, string apiHost)
    where TWebLoaderFactory : class, IWebLoaderFactory
    {
        if (!services.OfType<ServiceDescriptor>().Any(sd => sd.ServiceType == typeof(IWebLoaderFactory)
                && sd.ImplementationType == typeof(TWebLoaderFactory)))
            services.AddSingleton<IWebLoaderFactory, TWebLoaderFactory>();

        if (!services.OfType<ServiceDescriptor>().Any(sd => sd.ServiceType == typeof(IRateLimiterWebLoaderHostFactory)))
            services.AddSingleton<IRateLimiterWebLoaderHostFactory, RateLimiterWebLoaderHostFactory>();

        return services.AddSingleton<ILoaderServiceFactory<LoadData<ImportRequestOptions>>>((serviceProvider) =>
        {
            var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
            var webloaderHostFactory = serviceProvider.GetRequiredService<IRateLimiterWebLoaderHostFactory>();
            return new BrowserServiceClientFactory(httpClientFactory, webloaderHostFactory, hostKey, apiHost);
        });
    }
}