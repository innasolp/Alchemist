using Import.Interfaces;
using Import.Interfaces.Exceptions;
using Moq;
using System.Net;
using System.Text;
using WebLoader.Common;
using WebLoader.Interfaces;
using ImportRequestOptions = ShopImport.RequestOptions.RequestOptions;

namespace ShopImport.BrowserService.Client.UnitTest;

public class BrowserServiceClientErrorTest
{
    [Fact]
    public async Task LoadFromUrl_ThrowsLoaderServiceException_WhenHttpRequestErrorAsync()
    {
        var webLoaderMock = new Mock<IWebLoader>();

        var expectedBytes = Encoding.UTF8.GetBytes("hello world");
        var expectedStream = new MemoryStream(expectedBytes);

        var httpRequestException = new HttpRequestException(HttpRequestError.InvalidResponse, "service error", statusCode: HttpStatusCode.InternalServerError);
        var url = "http://example";

        webLoaderMock
            .Setup(w => w.LoadFromUrl(It.IsAny<string>(), It.IsAny<WebLoader.Interfaces.RequestOptions?>()))
            .Returns((Func<string, WebLoader.Interfaces.RequestOptions?, Task<Stream>>)((u, _) =>
            {
                if (u == "http://host")
                    return Task.FromResult<Stream>(expectedStream);
                throw httpRequestException;
            }));

        var errorMessage = $"Request error {httpRequestException.HttpRequestError}, status code {httpRequestException.StatusCode}. {httpRequestException.Message}";
        var resultException = await Assert.ThrowsAnyAsync<LoaderServiceException>(async () =>
                await Helper.LoadAsync(webLoaderMock, url, null, cancellationToken: CancellationToken.None));

        webLoaderMock.Verify(w => w.LoadFromUrl(url, It.IsAny<WebLoader.Interfaces.RequestOptions?>()), Times.AtLeastOnce);
        Assert.Contains(errorMessage, resultException.Message);
        Assert.Null(resultException.NeedsAction);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task LoadFromUrl_ThrowsLoaderServiceExceptionWithWaitActionNeed_WhenAccessHttpRequestErrorAsync(HttpStatusCode httpStatusCode)
    {
        var webLoaderMock = new Mock<IWebLoader>();

        var expectedBytes = Encoding.UTF8.GetBytes("hello world");
        var expectedStream = new MemoryStream(expectedBytes);

        var httpRequestException = new HttpRequestException(HttpRequestError.InvalidResponse, "service error", statusCode: httpStatusCode);
        var url = "http://example";

        webLoaderMock
            .Setup(w => w.LoadFromUrl(It.IsAny<string>(), It.IsAny<WebLoader.Interfaces.RequestOptions?>()))
            .Returns((Func<string, WebLoader.Interfaces.RequestOptions?, Task<Stream>>)((u, _) =>
            {
                if (u == "http://host")
                    return Task.FromResult<Stream>(expectedStream);
                throw httpRequestException;
            }));

        var errorMessage = $"Request error {httpRequestException.HttpRequestError}, status code {httpRequestException.StatusCode}. {httpRequestException.Message}";
        var resultException = await Assert.ThrowsAnyAsync<LoaderServiceException>(async () =>
                await Helper.LoadAsync(webLoaderMock, url, null, cancellationToken: CancellationToken.None));

        webLoaderMock.Verify(w => w.LoadFromUrl(url, It.IsAny<WebLoader.Interfaces.RequestOptions?>()), Times.AtLeastOnce);
        Assert.Contains(errorMessage, resultException.Message);
        Assert.Equal(LoaderServiceAction.RetryAfter, resultException.NeedsAction);
    }

    [Fact]
    public async Task LoadFromUrl_ThrowsLoaderServiceExceptionWithResetNeeded_WhenNsredirectLoopErrorAsync()
    {
        var webLoaderMock = new Mock<IWebLoader>();

        var expectedBytes = Encoding.UTF8.GetBytes("hello world");
        var expectedStream = new MemoryStream(expectedBytes);

        var webloaderException = new WebLoaderException(NsError.NS_ERROR_REDIRECT_LOOP, "service error");
        var url = "http://example";

        webLoaderMock
            .Setup(w => w.LoadFromUrl(It.IsAny<string>(), It.IsAny<WebLoader.Interfaces.RequestOptions?>()))
            .Returns((Func<string, WebLoader.Interfaces.RequestOptions?, Task<Stream>>)((u, _) =>
            {
                if (u == "http://host")
                    return Task.FromResult<Stream>(expectedStream);
                throw webloaderException;
            }));

        var resultException = await Assert.ThrowsAnyAsync<LoaderServiceException>(async () =>
                await Helper.LoadAsync(webLoaderMock, url, null, cancellationToken: CancellationToken.None));

        webLoaderMock.Verify(w => w.LoadFromUrl(url, It.IsAny<WebLoader.Interfaces.RequestOptions?>()), Times.AtLeastOnce);
        Assert.Contains(webloaderException.Message, resultException.Message);
        Assert.Equal(LoaderServiceAction.Reset, resultException.NeedsAction);
    }

    [Fact]
    public async Task LoadFromForbiddenRouteUrl_CallsWebLoaderTryLoadFromRoute_ThrowsExceptionRouteFailedAsync()
    {
        var webLoaderMock = new Mock<IWebLoader>();

        var errorMessage = "403 error";
        var expectedBytes = Encoding.UTF8.GetBytes(errorMessage);
        var expectedStream = new MemoryStream(expectedBytes);

        var url = "http://example";
        var routeUrl = "http://example/api";

        webLoaderMock
            .Setup(w => w.TryLoadFromRoute("http://host",
                It.IsAny<Func<string, bool>>(),
                It.IsAny<WebLoader.Interfaces.RequestOptions?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, expectedStream));

        webLoaderMock
            .Setup(w => w.TryLoadFromRoute(url, It.Is<Func<string, bool>>(f => f.Invoke(routeUrl)),
                    It.IsAny<WebLoader.Interfaces.RequestOptions?>(),
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, expectedStream));

        var loaderOptions = new ImportRequestOptions { RouteUrlFormat = routeUrl };

        var ex = await Assert.ThrowsAnyAsync<LoaderServiceException>(async () =>
                await Helper.LoadAsync(webLoaderMock, url, new LoadData<ImportRequestOptions> { Options = loaderOptions }, cancellationToken: CancellationToken.None));

        Assert.Contains($"Route {routeUrl} on page {url} failed. {errorMessage}", ex.Message);

        webLoaderMock.Verify(w => w.TryLoadFromRoute(url,
            It.Is<Func<string, bool>>(f => f.Invoke(routeUrl)),
            It.IsAny<WebLoader.Interfaces.RequestOptions?>(),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }
}