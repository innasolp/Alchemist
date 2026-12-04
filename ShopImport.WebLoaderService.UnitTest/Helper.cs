using Import.Interfaces;
using Moq;
using System.Net;
using System.Text;
using WebLoader.Interfaces;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;

namespace ShopImport.WebLoaderService.UnitTest;

internal class CookieMockHttpMessageHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri?.AbsolutePath == "/browserdata/getCookies")
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("[]", Encoding.UTF8, "application/json")
            });
        }
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}

internal static class Helper
{
    public static async Task<WebLoaderService> CreateAsync(Mock<IWebLoader> webLoaderMock,
        ImportRequestOptions? hostRequestOptions = null,
        RateLimiterOptions? rateLimiterOptions = null)
    {
        webLoaderMock.SetupGet(w => w.IsStarted).Returns(false);
        webLoaderMock.Setup(w => w.Start()).Returns(async () =>
        {
            webLoaderMock.SetupGet(x => x.IsStarted).Returns(true);
            await Task.CompletedTask;
            return true;
        });

        var host = "http://host";

        var rateLimiter = new RatelimiterWebLoader(webLoaderMock.Object,
            new RateLimiterOptions { WindowMilliseconds = rateLimiterOptions?.WindowMilliseconds ?? 100 });

        var httpClient = new HttpClient(new CookieMockHttpMessageHandler())
        {
            BaseAddress = new Uri("http://localhost/")
        };
        return new WebLoaderService(httpClient, "test", host, rateLimiter, hostRequestOptions: hostRequestOptions, browserDataLoader: null, browserDataLauncher: null, requestHeaders: null);
    }

    public static async Task<Stream> LoadAsync(Mock<IWebLoader> webLoaderMock, string url, LoadData<ImportRequestOptions>? data = null,
        ImportRequestOptions? hostRequestOptions = null,
        RateLimiterOptions? rateLimiterOptions = null,
        CancellationToken cancellationToken = default)
    {
        var webLoaderService = await CreateAsync(webLoaderMock, hostRequestOptions, rateLimiterOptions);

        await webLoaderService.Start(CancellationToken.None);

        return await webLoaderService.Load(url, data, cancellationToken);
    }

    public static async Task<Stream> LoadHostAsync(Mock<IWebLoader> webLoaderMock, string hostUrl,
        ImportRequestOptions? hostRequestOptions = null,
        RateLimiterOptions? rateLimiterOptions = null,
        CancellationToken cancellationToken = default)
    {
        var client = await CreateAsync(webLoaderMock, hostRequestOptions, rateLimiterOptions);

        await client.Start(CancellationToken.None);

        return await client.LoadHostPage(hostUrl, cancellationToken);
    }
}