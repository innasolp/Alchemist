using Import.Settings.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Collections.Concurrent;
using System.Reflection;
using WebLoader.Interfaces;

namespace ShopImport.WebLoaderService.UnitTest;

/// <summary>
/// Tests for the cached loader lifecycle in the web loader host factory.
/// A reference has to be taken while the factory lock is held: otherwise the last existing service
/// can dispose the loader between handing it out and taking the reference.
/// The internal factory is resolved through the public DI registration.
/// </summary>
public class RateLimiterWebLoaderHostFactoryTest
{
    // Matches TestWebLoaderFactory by the implementation type name convention of TryGetFactoryByTypeName.
    private const string WebLoaderSettingsName = "WebLoader";

    private const string WebLoaderTypeName = "TestWebLoader";

    private const string Host = "http://example";

    private readonly Mock<IImportSettings> _importSettingsMock = new();

    private readonly Mock<IImportSettingsProvider> _settingsProviderMock = new();

    private readonly IRateLimiterWebLoaderHostFactory _sut;

    private readonly TestWebLoaderFactory _webLoaderFactory;

    public RateLimiterWebLoaderHostFactoryTest()
    {
        var provider = new ServiceCollection()
            .AddWebLoaderServiceFactory<TestWebLoaderFactory>("ShopUrl", "http://localhost/")
            .BuildServiceProvider();

        _webLoaderFactory = (TestWebLoaderFactory)provider.GetRequiredService<IWebLoaderFactory>();
        _sut = provider.GetRequiredService<IRateLimiterWebLoaderHostFactory>();

        var webLoaderSettings = new Mock<IServiceSettings>();
        webLoaderSettings.SetupGet(s => s.ImplementationTypeName).Returns(WebLoaderTypeName);

        _settingsProviderMock
            .Setup(p => p.TryGetServiceSettings(It.IsAny<IImportSettings>(),
                WebLoaderSettingsName, out It.Ref<IServiceSettings>.IsAny))
            .Returns((IImportSettings settings, string name, out IServiceSettings serviceSettings) =>
            {
                serviceSettings = webLoaderSettings.Object;
                return true;
            });
    }

    [Fact]
    public async Task GetRateLimiterWebLoader_WhenLastButOneOwnerDisposesCachedLoader_KeepsItUsableAsync()
    {
        var firstOwner = Get();
        var secondOwner = Get();

        Assert.Same(firstOwner, secondOwner);
        Assert.Equal(1, _webLoaderFactory.CreateCount);

        // The first owner releases the shared loader while the second one still works with it.
        await firstOwner.DisposeAsync();

        // The loader was handed out with its own reference already taken, so the last service
        // could not dispose it while the second owner was getting it.
        Assert.True(secondOwner.TryIncrementRef());
        await secondOwner.DisposeAsync();

        await secondOwner.DisposeAsync();

        Assert.Single(_webLoaderFactory.CreatedWebLoaders);
        _webLoaderFactory.CreatedWebLoaders[0].Verify(w => w.DisposeAsync(), Times.Once);

        var nextOwner = Get();

        Assert.NotSame(firstOwner, nextOwner);
        Assert.Equal(2, _webLoaderFactory.CreateCount);
        Assert.True(nextOwner.TryIncrementRef());

        await nextOwner.DisposeAsync();
        await nextOwner.DisposeAsync();
    }

    [Fact]
    public async Task GetRateLimiterWebLoader_WhenGetInterleavesWithLastOwnerDispose_ReturnsNotDisposedLoaderAsync()
    {
        var disposingLoader = Get();

        IRateLimiterWebLoader? interleavedLoader = null;
        var interleavedIsUsable = false;

        // The factory handler is subscribed first, so this one runs when the last reference is
        // already released and the loader disposal is in progress.
        disposingLoader.Disposed += async (_, _) =>
        {
            interleavedLoader = Get();
            interleavedIsUsable = interleavedLoader.TryIncrementRef();

            await ValueTask.CompletedTask;
        };

        await disposingLoader.DisposeAsync();

        Assert.NotNull(interleavedLoader);
        Assert.NotSame(disposingLoader, interleavedLoader);
        Assert.True(interleavedIsUsable);

        Assert.Equal(2, _webLoaderFactory.CreateCount);

        await interleavedLoader!.DisposeAsync();
        await interleavedLoader.DisposeAsync();

        foreach (var webLoader in _webLoaderFactory.CreatedWebLoaders)
            webLoader.Verify(w => w.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task GetRateLimiterWebLoader_ConcurrentlyWithLastOwnerDispose_NeverHandsOutDisposedLoaderAsync()
    {
        var held = Get();

        var failures = new ConcurrentBag<string>();

        for (var iteration = 0; iteration < 100; iteration++)
        {
            using var gate = new ManualResetEventSlim(false);

            // The new service asks the factory for the loader at the same moment when the last
            // existing service disposes the cached one.
            var handOverTask = Task.Run(() =>
            {
                gate.Wait();

                var handedOut = Get();

                if (!handedOut.TryIncrementRef())
                    failures.Add($"Iteration {iteration}: GetRateLimiterWebLoader returned an already disposed loader.");

                return handedOut;
            });

            var releaseTask = Task.Run(async () =>
            {
                gate.Wait();
                await held.DisposeAsync();
            });

            gate.Set();

            await Task.WhenAll(handOverTask, releaseTask);

            var next = handOverTask.Result;

            // Releases the reference taken by the check above, the owner reference stays with `next`.
            await next.DisposeAsync();

            held = next;
        }

        Assert.Empty(failures);

        // The loader of the last owner is alive, so it has to stay cached and has to be handed out again.
        var cachedAgain = Get();

        Assert.Same(held, cachedAgain);
        Assert.True(cachedAgain.TryIncrementRef());

        await cachedAgain.DisposeAsync();
        await cachedAgain.DisposeAsync();
        await cachedAgain.DisposeAsync();

        foreach (var webLoader in _webLoaderFactory.CreatedWebLoaders)
            webLoader.Verify(w => w.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task GetRateLimiterWebLoader_SubscribesDisposedHandlerOncePerCreatedLoaderAsync()
    {
        var first = Get();
        var second = Get();
        var third = Get();

        Assert.Same(first, second);
        Assert.Same(second, third);

        // Every call would add one more Disposed handler to the same cached loader.
        Assert.Equal(1, DisposedHandlerCount(first));

        await first.DisposeAsync();
        await second.DisposeAsync();
        await third.DisposeAsync();
    }

    private IRateLimiterWebLoader Get()
        => _sut.GetRateLimiterWebLoader(_settingsProviderMock.Object, _importSettingsMock.Object, Host);

    private static int DisposedHandlerCount(IRateLimiterWebLoader webLoader)
    {
        // The compiler generated backing field of the RatelimiterWebLoader.Disposed event.
        var field = typeof(RatelimiterWebLoader)
            .GetField(nameof(RatelimiterWebLoader.Disposed), BindingFlags.Instance | BindingFlags.NonPublic);

        return (field?.GetValue(webLoader) as MulticastDelegate)?.GetInvocationList().Length ?? 0;
    }

    public sealed class TestWebLoaderFactory : IWebLoaderFactory
    {
        private readonly List<Mock<IWebLoader>> _createdWebLoaders = [];

        private int _createCount;

        public int CreateCount => _createCount;

        public IReadOnlyList<Mock<IWebLoader>> CreatedWebLoaders
        {
            get { lock (_createdWebLoaders) return [.. _createdWebLoaders]; }
        }

        public IWebLoader CreateWebLoader()
        {
            Interlocked.Increment(ref _createCount);

            var webLoader = new Mock<IWebLoader>();

            lock (_createdWebLoaders)
                _createdWebLoaders.Add(webLoader);

            return webLoader.Object;
        }
    }
}
