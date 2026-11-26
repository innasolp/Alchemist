using Import.Factory.Interfaces;
using Import.Interfaces;
using Import.Settings.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Headers;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;

namespace ShopImport.BrowserService.Client;

public class BrowserServiceClientFactory : ILoaderServiceFactory<LoadData<ImportRequestOptions>>
{
    private readonly HttpClient _httpClient;

    private readonly IRateLimiterWebLoaderHostFactory _webLoaderHostFactory;

    private readonly string _hostKey;

    public const string WebLoader = "WebLoader";

    public const string RequestHeaders = "RequestHeaders";

    public const string HostRequestOptions = "HostRequestOptions";

    public const string RateLimiterOptions = "RateLimiterOptions";

    public const string BrowserDataLoader = "BrowserDataLoader";

    public const string BrowserLauncher = "BrowserLauncher";

    public BrowserServiceClientFactory(IHttpClientFactory httpClientFactory,
        IRateLimiterWebLoaderHostFactory webLoaderHostFactory,
        string hostKey,
        [FromKeyedServices(nameof(BrowserServiceClientFactory))] string apiHost)
    {
        _webLoaderHostFactory = webLoaderHostFactory;
        _hostKey = hostKey;
        _httpClient = httpClientFactory.CreateClient(apiHost);
        _httpClient.BaseAddress = new Uri(apiHost);
        _httpClient.DefaultRequestHeaders.Accept.Clear();
        _httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public ILoaderService<LoadData<ImportRequestOptions>> Create(string name, IImportSettingsProvider importSettingsProvider, IImportSettings importSettings)
    {
        if (!importSettingsProvider.TryGet<string>(importSettings, _hostKey, out var host)
        || string.IsNullOrEmpty(host))
            throw new InvalidDataException($"host settings for key {_hostKey} for service {name} not found.");

        if (!Uri.TryCreate(host, UriKind.Absolute, out _))
            throw new InvalidDataException($"Invalid host value for settings {name}.");

        if (!importSettingsProvider.TryGetServiceSettings(importSettings, WebLoader, out var webLoaderSettings)
            || webLoaderSettings == null)
            throw new InvalidDataException($"{WebLoader} in settings {name} not exists.");

        importSettingsProvider.TryGetService<RequestHeaders>(importSettings, RequestHeaders, out var requestHeaders);
        importSettingsProvider.TryGetService<ImportRequestOptions>(importSettings, HostRequestOptions, out var hostRequestOptions);
        importSettingsProvider.TryGetService<RateLimiterOptions>(importSettings, RateLimiterOptions, out var rateLimiterOptions);

        importSettingsProvider.TryGetServiceSettings(importSettings, BrowserDataLoader, out var browserDataLoader);
        importSettingsProvider.TryGetServiceSettings(importSettings, BrowserLauncher, out var browserLauncher);

        var webLoader = _webLoaderHostFactory.GetRateLimiterWebLoader(webLoaderSettings, host, rateLimiterOptions);

        return new BrowserServiceClient(
            _httpClient,
            name,
            host,
            webLoader,
            hostRequestOptions,
            browserDataLoader?.ImplementationTypeName,
            browserLauncher?.ImplementationTypeName,
            requestHeaders);
    }

    Type IFactory.GetServiceType()
    {
        return typeof(BrowserServiceClient);
    }
}