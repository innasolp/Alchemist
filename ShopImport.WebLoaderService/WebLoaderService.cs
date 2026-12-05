using BrowserDataLoader.Interfaces;
using Import.Interfaces;
using Import.Interfaces.Exceptions;
using Polly.RateLimiting;
using ShopImport.RequestOptions;
using ShopImport.WebLoaderService;
using System.Net.Http.Json;
using System.Text.Json;
using System.Web;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;
using WebLoaderRequestOptions = WebLoader.Interfaces.RequestOptions;

namespace ShopImport.WebLoaderService;

public class WebLoaderService : ILoaderService<LoadData<ImportRequestOptions>>
{
    private readonly HttpClient _httpClient;
    private readonly IRateLimiterWebLoader _rateLimiterWebLoader;

    private readonly string? _browserDataLoader;
    private readonly string? _browserDataLauncher;
    private readonly ImportRequestOptions? _hostRequestOptions;
    private readonly RequestHeaders? _requestHeaders;
    private readonly string _host;

    public WebLoaderService(HttpClient httpClient,
        string name,
        string host,
        IRateLimiterWebLoader ratelimiterWebLoader,
        ImportRequestOptions? hostRequestOptions = null,
        string? browserDataLoader = null,
        string? browserDataLauncher = null,
        RequestHeaders? requestHeaders = null,
        bool incrementReference = true)
    {
        _httpClient = httpClient;
        _rateLimiterWebLoader = ratelimiterWebLoader;
        if (incrementReference)
            _rateLimiterWebLoader.IncrementRef();

        Name = name;
        _host = host;
        _hostRequestOptions = hostRequestOptions;
        _browserDataLoader = browserDataLoader;
        _browserDataLauncher = browserDataLauncher;
        _requestHeaders = requestHeaders;
    }

    private const int DefaultRequestTimeoutMilliseconds = 5000;

    public string Name { get; }

    private readonly Guid _connectionId = Guid.NewGuid();

    bool ILoaderService<LoadData<ImportRequestOptions>>.IsStarted => _rateLimiterWebLoader.IsStarted(_connectionId);

    private readonly Dictionary<string, IEnumerable<ICookieData>> _hostCookies = [];

    private static bool TryGetUriHost(string url, out string host)
    {
        host = string.Empty;
        if (string.IsNullOrWhiteSpace(url))
            return false;

        if (!url.Contains("://"))
        {
            url = "https://" + url;
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? parsedUri))
        {
            host = parsedUri.Host; // "example.com"
            return true;
        }

        return false;
    }

    public async Task<IEnumerable<ICookieData>> LoadCookies(string host, CancellationToken token = default)
    {
        var hostPath = HttpUtility.UrlEncode(host);

        try
        {
            var response = await _httpClient.GetAsync($"browserdata/getCookies/{_browserDataLoader}/{hostPath}", token);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return [];

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<CookieData>>(token);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            return [];
        }
    }

    public async Task LaunchBrowser(string url, CancellationToken token = default)
    {
        var encodedBrowserLauncher = HttpUtility.UrlEncode(_browserDataLauncher);
        var encodedHost = HttpUtility.UrlEncode(url);
        var requestUrl = $"browserdata/launch?browser={encodedBrowserLauncher}&url={encodedHost}";

        var response = await _httpClient.PostAsync(requestUrl, null, token);
        response.EnsureSuccessStatusCode();
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _rateLimiterWebLoader.DisposeAsync();
    }

    public async Task<Stream> Load(string url, LoadData<ImportRequestOptions>? data, CancellationToken cancellationToken = default)
    {
        IEnumerable<ICookieData>? cookies = null;
        if (TryGetUriHost(url, out var host) && _hostCookies.TryGetValue(host, out var cookieDatas))
            cookies = cookieDatas;

        var headers = _requestHeaders != null
            ? HeadersHelper.GetHeadersForRequest(_requestHeaders, cookies ?? [])
            : [];

        try
        {
            if (data?.Options?.LoadingType == LoadingType.WaitForUrl)
                return await WaitForUrlAsync(url, data?.Options?.RouteUrlFormat ?? url,
                    data?.Parameters,
                    data?.Options?.RequestTimeoutMilliseconds, headers, cancellationToken);

            if (!string.IsNullOrEmpty(data?.Options?.RouteUrlFormat) &&
                data?.Options?.LoadingType != LoadingType.Simple
                && data?.Options?.LoadingType != LoadingType.Api)
                return await LoadFromRouteUrl(url,
                    data?.Options?.RouteUrlFormat,
                    data?.Options?.LoadingType,
                    data?.Parameters,
                    data?.Options?.RequestTimeoutMilliseconds, headers, cancellationToken);

            if (data?.Options?.LoadingType == LoadingType.Api)
                return await LoadFromApi(url, data?.Options, data?.Parameters, headers, cancellationToken);

            return await LoadFromUrl(url, timeoutInMilliseconds: data?.Options?.RequestTimeoutMilliseconds, headers: headers, cancellationToken: cancellationToken);
        }
        catch (WebLoader.Common.WebLoaderException e)
        {
            throw GetLoaderServiceException(e);
        }
        catch (HttpRequestException e)
        {
            throw GetLoaderServiceException(e);
        }
        catch (RateLimiterRejectedException rateLimiterEx)
        {
            throw GetLoaderServiceException(url, rateLimiterEx);
        }
        catch (TimeoutException timeoutEx)
        {
            throw GetLoaderServiceException(timeoutEx);
        }
#if DEBUG
        catch (Exception e)
        {
            throw;
        }
#endif        
    }

    static LoaderServiceException GetLoaderServiceException(string url, RateLimiterRejectedException rateLimiterEx)
    {
        if (rateLimiterEx.RetryAfter.HasValue)
        {
            var message = $"Load from url {url} must be retried after {rateLimiterEx.RetryAfter}.";
            return new RetryAfterLoaderServiceException(message, rateLimiterEx, rateLimiterEx.RetryAfter.Value);
        }
        else
        {
            var message = $"Load from url {url} failed with error.";
            return new NoActionLoaderServiceException(message, rateLimiterEx);
        }
    }

    private LoaderServiceException GetLoaderServiceException(HttpRequestException e)
    {
        var message = $"Request error {e.HttpRequestError}, status code {e.StatusCode}. {e.Message}";
        if (e.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            return new RetryAfterLoaderServiceException(message, e,
                TimeSpan.FromMilliseconds(_hostRequestOptions?.PauseTimeoutMilliseconds ?? DefaultRequestTimeoutMilliseconds));
        else if (e.StatusCode == System.Net.HttpStatusCode.Forbidden)
            return new RetryAfterLoaderServiceException(message, e,
                TimeSpan.FromMilliseconds(_hostRequestOptions?.PauseTimeoutMilliseconds ?? DefaultRequestTimeoutMilliseconds));
        else
            return new NoActionLoaderServiceException(message, e);
    }

    private static LoaderServiceException GetLoaderServiceException(WebLoader.Common.WebLoaderException e)
    {
        if (e.NsError == WebLoader.Common.NsError.NS_ERROR_REDIRECT_LOOP)
            return new ResetLoaderServiceException(e.Message, e);
        else
            return new NoActionLoaderServiceException(e.Message, e);
    }

    private LoaderServiceException GetLoaderServiceException(TimeoutException e)
    {
        return new RetryAfterLoaderServiceException("Request failed by timeout.", e,
                TimeSpan.FromMilliseconds(_hostRequestOptions?.PauseTimeoutMilliseconds ?? DefaultRequestTimeoutMilliseconds));
    }

    private async Task<Stream> LoadFromApi(string url,
        ImportRequestOptions? requestOptions,
        IEnumerable<string>? parameters,
        Dictionary<string, string>? headers = null,
        CancellationToken cancellationToken = default)
    {
        var httpMethod = !string.IsNullOrEmpty(requestOptions?.HttpMethod) ? new HttpMethod(requestOptions.HttpMethod) : HttpMethod.Get;

        object? requestData = null;
        if (requestOptions?.Data is not null)
        {
            var dataFormat = requestOptions.Data.ToString();
            if (dataFormat?.StartsWith("{") == true && IsValidJson(dataFormat)) dataFormat = $"{{{dataFormat}}}";
            requestData = parameters?.Any() == true ? string.Format(dataFormat, args: [.. parameters]) : requestOptions?.Data;
        }

        return await _rateLimiterWebLoader.ExecuteAsync(_connectionId,
                (webLoader, cancellationToken) =>
                webLoader.LoadFromApiUrl(url, httpMethod, requestData,
            new WebLoaderRequestOptions { Headers = headers, TimeoutInMilliseconds = requestOptions?.RequestTimeoutMilliseconds }),
                cancellationToken);
    }

    private static bool IsValidJson(string jsonString)
    {
        try
        {
            // Attempt to parse the string into a JsonDocument
            // or a specific object type.
            JsonDocument.Parse(jsonString);
            return true;
        }
        catch (JsonException)
        {
            // If parsing fails, it's not a valid JSON string
            return false;
        }
    }

    private async Task<Stream> LoadFromRouteUrl(string url,
        string routeUrlFormat,
        LoadingType? loadingType = null,
        IEnumerable<string>? parameters = null,
        int? timeoutInMilliseconds = null,
        Dictionary<string, string>? headers = null,
        CancellationToken cancellationToken = default)
    {
        var routeUrl = parameters?.Any() == true
            ? string.Format(routeUrlFormat, [.. parameters])
            : routeUrlFormat;

        var (success, result) = await _rateLimiterWebLoader.ExecuteAsync(_connectionId,
                (webLoader, cancellationToken) =>
                webLoader.TryLoadFromRoute(url, (url) => url.Contains(routeUrl, StringComparison.InvariantCultureIgnoreCase),
                    new WebLoaderRequestOptions
                    {
                        Headers = headers,
                        TimeoutInMilliseconds = timeoutInMilliseconds,
                        Parameters = new Dictionary<string, object>()
                        {
                            { "RouteType", loadingType?.ToString() ?? LoadingType.Route.ToString() }
                        }
                    },
                    cancellationToken),
                cancellationToken);

        if (!success)
        {
            if (result is null)
                throw new NoActionLoaderServiceException($"Route {routeUrl} on page {url} not found");
            else
            {
                using var streamReader = new StreamReader(result);
                var message = await streamReader.ReadToEndAsync(cancellationToken);
                streamReader.Close();
                throw new NoActionLoaderServiceException($"Route {routeUrl} on page {url} failed. {message}");
            }
        }

        return result;
    }

    private async Task<Stream> LoadFromUrl(string url,
        int? timeoutInMilliseconds = null,
        Dictionary<string, string>? headers = null,
        CancellationToken cancellationToken = default)
    {
        return await _rateLimiterWebLoader.ExecuteAsync(_connectionId,
                (webLoader, cancellationToken) =>
                webLoader.LoadFromUrl(url,
                    new WebLoaderRequestOptions
                    {
                        Headers = headers,
                        TimeoutInMilliseconds = timeoutInMilliseconds,
                        Parameters = new Dictionary<string, object>() { { "RouteUrl", url } }
                    }),
                cancellationToken);
    }

    private async Task<Stream> WaitForUrlAsync(string url,
        string routeUrlFormat,
        IEnumerable<string>? parameters = null,
        int? timeoutInMilliseconds = null,
        Dictionary<string, string>? headers = null,
        CancellationToken cancellationToken = default)
    {
        var routeUrl = parameters?.Any() == true
            ? string.Format(routeUrlFormat, [.. parameters])
            : routeUrlFormat;

        var result = await _rateLimiterWebLoader.ExecuteAsync(_connectionId,
                (webLoader, cancellationToken) =>
                webLoader.WaitForUrl(url, (url) => url.Contains(routeUrl, StringComparison.InvariantCultureIgnoreCase),
                    new WebLoaderRequestOptions
                    {
                        Headers = headers,
                        TimeoutInMilliseconds = timeoutInMilliseconds
                    }),
                cancellationToken);

        return result is not null ? result : throw new NoActionLoaderServiceException($"Route {routeUrl} on page {url} not found");
    }

    private async Task<int> ClearCookiesForHost(string host, CancellationToken token = default)
    {
        var encodedBrowserDataLoader = HttpUtility.UrlEncode(_browserDataLoader);
        var encodedHost = HttpUtility.UrlEncode(host);
        var url = $"browserdata/clearCookies?browser={encodedBrowserDataLoader}&host={encodedHost}";

        var response = await _httpClient.PostAsync(url, null, token);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadAsStringAsync(token);
        return int.TryParse(result, out var deleted) ? deleted : 0;
    }

    public async Task Reset(CancellationToken cancellationToken = default)
    {
        await _rateLimiterWebLoader.Reset(_host);

        if (!string.IsNullOrEmpty(_browserDataLoader))
        {
            await ClearCookiesForHost(_host, cancellationToken);
            if (TryGetUriHost(_host, out var host))
            {
                var cookies = await LoadCookies(host, cancellationToken);
                if (!_hostCookies.TryAdd(host, cookies))
                    _hostCookies[host] = cookies;
            }
        }
    }

    public async Task Start(CancellationToken token = default)
    {
        if (!_rateLimiterWebLoader.IsConnected(_connectionId))
            await _rateLimiterWebLoader.AddToPool(_connectionId, token);

        if (!await _rateLimiterWebLoader.Start(_connectionId, token))
            throw new InvalidOperationException($"Failed to start web loader for connection {_connectionId}");

        using var hostPage = await LoadHostPage(_host, token);
    }

    public async Task Close(CancellationToken token = default)
    {
        await _rateLimiterWebLoader.Close(_connectionId, token);
    }

    public async Task<Stream> LoadHostPage(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            IEnumerable<ICookieData>? cookies = null;
            if (TryGetUriHost(url, out var host))
            {
                cookies = await LoadCookies(host, cancellationToken);
                if (!_hostCookies.TryAdd(host, cookies))
                    _hostCookies[host] = cookies;
            }

            var headers = _requestHeaders != null
                ? HeadersHelper.GetHeadersForRequest(_requestHeaders, cookies ?? [])
                : null;

            if (_hostRequestOptions is null || string.IsNullOrEmpty(_hostRequestOptions?.RouteUrlFormat)
                || _hostRequestOptions.LoadingType == LoadingType.Simple)
                return await LoadFromUrl(url, timeoutInMilliseconds: _hostRequestOptions?.RequestTimeoutMilliseconds, headers: headers, cancellationToken: cancellationToken);

            if (_hostRequestOptions.LoadingType == LoadingType.WaitForUrl)
                return await WaitForUrlAsync(url, _hostRequestOptions.RouteUrlFormat, null, _hostRequestOptions.RequestTimeoutMilliseconds,
                    headers: headers, cancellationToken: cancellationToken);

            return await LoadFromRouteUrl(url, _hostRequestOptions.RouteUrlFormat,
                _hostRequestOptions.LoadingType,
                timeoutInMilliseconds: _hostRequestOptions.RequestTimeoutMilliseconds,
                headers: headers,
                cancellationToken: cancellationToken);
        }
        catch (WebLoader.Common.WebLoaderException e)
        {
            throw GetLoaderServiceException(e);
        }
        catch (HttpRequestException e)
        {
            throw GetLoaderServiceException(e);
        }
        catch (RateLimiterRejectedException rateLimiterEx)
        {
            throw GetLoaderServiceException(url, rateLimiterEx);
        }
        catch (TimeoutException timeoutEx)
        {
            throw GetLoaderServiceException(timeoutEx);
        }
#if DEBUG
        catch (Exception e)
        {
            throw;
        }
#endif   
    }
}