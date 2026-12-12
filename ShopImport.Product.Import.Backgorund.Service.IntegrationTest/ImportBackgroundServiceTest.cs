using ShopImport.Product.BeautyAndHealth;
using ShopImport.Product.Import.Background.Service.IntegrationTest.Infrastructure;
using ShopImport.Test.Server.Fixtures;
using ShopImport.Test.SettingsAPIFactory;
using ShopImport.Test.SignalRWebAppFactory;
using Microsoft.VisualStudio.Threading;
using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Test.DbContainer.Abstractions;
using Test.PostgresqlTestContainer;
using Test.RedisTestContainer;
using Xunit;
using Xunit.Abstractions;
namespace ShopImport.Product.Import.Background.Service.IntegrationTest;

[Collection(nameof(PostgresRedisDbCollection))]
public class ImportBackgroundServiceTest(ITestOutputHelper outputHelper,

    DbTestContainerFixture<PostgresqlTestDbContainer> postgresFixture,
    DbTestContainerFixture<RedisTestDbContainer> redisFixture) : LoggedContextTest(outputHelper)
{
    private record ShopSettingsWithServices(Infrastructure.ShopSettings ShopSettings, Infrastructure.ShopSettings[] Services);

    private async Task<ImportBackgroundServiceWebAppFactory> CreateWebAppFactoryAsync(int redisIndex, string childjobstorage, int[] ports)
    {
        if (ports.Length < 6)
            throw new Exception($"No 6 ports in range");
        var webAppFactory = new ImportBackgroundServiceWebAppFactory(postgresFixture.Container, redisFixture.Container, "serviceMessageTestDb",
             ports[0], ports[1], ports[2], ports[3], ports[4], ports[5], redisIndex, childjobstorage);

        await webAppFactory.InitializeAsync();

        webAppFactory.FixtureLoggingContext.LoggedMessage += Log;
        webAppFactory.ShopApiFixtureLoggingContext.LoggedMessage += Log;
        webAppFactory.SettingsApiFixtureLoggingContext.LoggedMessage += Log;

        return webAppFactory;
    }

    private async Task ClearWebAppFactoryAsync(ImportBackgroundServiceWebAppFactory webAppFactory)
    {
        webAppFactory.FixtureLoggingContext.LoggedMessage -= Log;
        webAppFactory.ShopApiFixtureLoggingContext.LoggedMessage -= Log;
        webAppFactory.SettingsApiFixtureLoggingContext.LoggedMessage -= Log;

        try
        {
            await (webAppFactory as IAsyncLifetime).DisposeAsync();
        }
        catch (Exception ex) when (IsHostShutdownCancellation(ex))
        {
            // Известная проблема Hangfire: BackgroundJobServerHostedService.StopAsync бросает
            // OperationCanceledException при остановке хоста, и Host.StopAsync оборачивает её
            // в AggregateException. Остановка хоста после успешных проверок не является ошибкой теста.
        }
    }

    private static bool IsHostShutdownCancellation(Exception ex)
    {
        if (ex is OperationCanceledException)
            return true;

        return ex is AggregateException aggregate
            && aggregate.Flatten().InnerExceptions.All(inner => inner is OperationCanceledException);
    }

    [Fact]
    public async Task HelloResponseWhenStartingSuccessAsync()
    {
        // Dispose выполняется вручную в ClearWebAppFactoryAsync: WebApplicationFactory
        // не защищён от повторного DisposeAsync, а остановка Hangfire-хоста бросает
        // OperationCanceledException, которую нужно подавить один раз.
        var webAppFactory = await CreateWebAppFactoryAsync(1, "start", [8058, 8059, 8208, 8209, 8310, 8311]);

        try
        {
            var httpClient = webAppFactory.CreateClient();
            var response = await httpClient.GetAsync("/");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var hello = await response.Content.ReadAsStringAsync();
            Assert.Equal("Hello ImportBackgroundService!", hello);
        }
        finally
        {
            await ClearWebAppFactoryAsync(webAppFactory);
        }
    }

    [Fact]
    public async Task WaitForImportMessageAsync()
    {
        var webAppFactory = await CreateWebAppFactoryAsync(2, "importmessagewait", [8060, 8061, 8210, 8211, 8312, 8313]);

        var importReceiver = webAppFactory.CreateImportItemReceiver();
        AsyncAutoResetEvent asyncAutoResetEvent = new();
        void onHandleProductMessage(object obj) => asyncAutoResetEvent.Set();
        void onHandleCategoryMessage(object obj) => asyncAutoResetEvent.Set();

        await importReceiver.Start();
        importReceiver.On("product", onHandleProductMessage, typeof(BeautyAndHealthProductData));
        importReceiver.On("category", onHandleCategoryMessage, typeof(CategoryData.CategoryData));

        var httpClient = webAppFactory.CreateClient();

        var tokenSource = new CancellationTokenSource();
        tokenSource.CancelAfter(120000);

        try
        {
            await asyncAutoResetEvent.WaitAsync(tokenSource.Token);

            OutputHelper.WriteLine("Event set");
        }
        catch
        {
            OutputErrors();
            OutputWarnings();

            throw;
        }
        finally
        {
            await importReceiver.Stop();

            await ClearWebAppFactoryAsync(webAppFactory);
        }
    }


    [Fact]
    public async Task NewShopSettingsHandlingWhenNewShopSettingsSavedAsync()
    {
        var shopSettingsName = Guid.NewGuid().ToString();

        AsyncAutoResetEvent asyncAutoResetEvent = new();
        async Task onShopSettingsCreatedAsync(string msgId, Data.ShopSettings settings)
        {
            if (settings.Name == shopSettingsName)
                asyncAutoResetEvent.Set();

            await Task.FromResult(true);
        }

        var webAppFactory = await CreateWebAppFactoryAsync(3, "importnewshopsettings", [8062, 8063, 8212, 8213, 8314, 8315]);

        await using var messageReceiver = SignalRHelper.CreateTestSignalRMessageHubAckReceiver(webAppFactory.Services, webAppFactory.SignalRTestServer, "ackevents");
        await messageReceiver.Start();
        await messageReceiver.On<Data.ShopSettings>(Messages.Common.Messages.ShopSettingsCreated, onShopSettingsCreatedAsync);

        var httpClient = webAppFactory.CreateClient();

        var shopTokenSource = new CancellationTokenSource();
        shopTokenSource.CancelAfter(10000);

        var shop = await CreateNewShopAsync(webAppFactory, shopTokenSource.Token) ?? throw new InvalidOperationException("Shop creation returned null");

        var shopSettings = await CreateNewShopSettingsAsync(webAppFactory, shop.Id, shopSettingsName, shopTokenSource.Token) ?? throw new InvalidOperationException("ShopSettings creation returned null");

        var token = new CancellationToken();
        var task = asyncAutoResetEvent.WaitAsync(token);

        try
        {
            await task.WaitAsync(TimeSpan.FromMilliseconds(120000), token);

            // Тестовый ресивер и worker получают сообщение из хаба параллельно, поэтому
            // сразу после срабатывания события лог worker'а может быть ещё не записан.
            // Дожидаемся именно его, чтобы проверка не зависела от гонки.
            var expectedLog = $"Handling of settings {shopSettings.Name} for shop id={shopSettings.ShopId} started";
            var logDeadline = DateTime.UtcNow.AddMilliseconds(60000);
            while (DateTime.UtcNow < logDeadline && !LogMessages.Any(m => m.Message.Contains(expectedLog)))
                await Task.Delay(100, token);

            Assert.Contains(LogMessages, m => m.Message.Contains(expectedLog));

            OutputHelper.WriteLine("Event set");
        }
        catch
        {
            OutputErrors();
            OutputWarnings();

            throw;
        }
        finally
        {
            await ClearWebAppFactoryAsync(webAppFactory);
        }
    }

    private async Task<Data.Shop?> CreateNewShopAsync(ImportBackgroundServiceWebAppFactory webAppFactory, CancellationToken cancellationToken = default)
    {
        var shop = new Data.Shop { Name = "Test", Url = $"https://{Guid.NewGuid()}" };
        var response = await webAppFactory.ShopApiClient.PutAsJsonAsync($"api/Shop", shop, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Data.Shop>(cancellationToken);
    }

    private static async Task<Infrastructure.ShopSettings?> CreateNewShopSettingsAsync(ImportBackgroundServiceWebAppFactory webAppFactory,
        int shopId, string name, CancellationToken cancellationToken = default)
    {

        var shopSettings = SettingsTestRepository.CreateProductShopSettings(shopId, name);
        var services = SettingsTestRepository.CreateShopSettingsServicesTestData(shopSettings);
        var settingsData = new { ShopSettings = shopSettings, Services = services.ToArray() };
        var settingsPutResponse = await webAppFactory.ShopSettingsApiClient.PostAsJsonAsync("api/Settings/save", settingsData, cancellationToken);
        settingsPutResponse.EnsureSuccessStatusCode();

        var result = await settingsPutResponse.Content.ReadFromJsonAsync<ShopSettingsWithServices>(cancellationToken);
        return result?.ShopSettings;
    }
}