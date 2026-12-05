using Moq;
using System.Diagnostics;
using System.Text;
using WebLoader.Interfaces;
using Xunit.Abstractions;

namespace ShopImport.WebLoaderService.UnitTest;

public class WebLoaderServiceRatelimiterTest(ITestOutputHelper testOutputHelper)
{
    private readonly ITestOutputHelper _testOutputHelper = testOutputHelper;

    [Fact]
    public async Task TryIncrementRef_WhenLoaderDisposed_ReturnsFalseAsync()
    {
        var webLoaderMock = new Mock<IWebLoader>();
        webLoaderMock.SetupGet(w => w.IsStarted).Returns(false);

        var rateLimiter = new RatelimiterWebLoader(webLoaderMock.Object);
        rateLimiter.IncrementRef();

        await rateLimiter.DisposeAsync();

        Assert.False(rateLimiter.TryIncrementRef());
    }

    [Theory]
    [InlineData(5000, 300)]
    [InlineData(100, 500)]
    public async Task TaskWhenAllLoadFromUrl_SuccessAsync(int windowMilliseconds, int delay)
    {
        var webLoaderMock = new Mock<IWebLoader>();

        var ids = Enumerable.Range(0, 10).ToArray();

        var urls = ids.Select(i => $"http://example/{i}").ToArray();

        var expectedStreams = new Dictionary<string, Stream>();
        foreach (var id in ids)
        {
            var expectedBytes = Encoding.UTF8.GetBytes($"hello world {id}");
            expectedStreams.Add(urls[id], new MemoryStream(expectedBytes));
        }

        var defaultStream = new MemoryStream(Encoding.UTF8.GetBytes("default"));

        webLoaderMock
            .Setup(w => w.LoadFromUrl(It.IsAny<string>(), It.IsAny<WebLoader.Interfaces.RequestOptions?>()))
            .Returns(async (string url, WebLoader.Interfaces.RequestOptions? loadOptions) =>
            {
                _testOutputHelper.WriteLine($"Load from  {url} started at {DateTime.Now}");
                await Task.Delay(delay);
                _testOutputHelper.WriteLine($"Load from  {url} completed at {DateTime.Now}");
                return expectedStreams.TryGetValue(url, out var result)
                    ? result
                    : defaultStream;
            });

        var client = await Helper.CreateAsync(webLoaderMock,
            rateLimiterOptions: new RateLimiterOptions { WindowMilliseconds = windowMilliseconds });

        await client.Start();

        async Task<Stream> loadCall(int id)
        {
            return await client.Load(urls[id], null,
                    cancellationToken: CancellationToken.None);
        }

        var tasks = ids.Select(loadCall).ToArray();

        var stopWatch = new Stopwatch();
        stopWatch.Start();
        var streams = await Task.WhenAll(tasks);
        stopWatch.Stop();

        Assert.Equal(ids.Length, streams.Length);
        webLoaderMock.Verify(w => w.Start(), Times.Once);
        webLoaderMock.Verify(w => w.LoadFromUrl(It.IsIn(urls), It.IsAny<WebLoader.Interfaces.RequestOptions?>()), Times.Exactly(ids.Length));
        Assert.True(stopWatch.Elapsed.TotalMilliseconds >= windowMilliseconds * (ids.Length - 1));
    }
}
