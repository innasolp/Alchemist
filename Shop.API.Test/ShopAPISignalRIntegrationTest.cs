using ShopImport.Product.SignalR;
using ShopImport.Test.Log;
using ShopImport.Test.Server.Fixtures;
using ShopImport.Test.SignalRWebAppFactory;
using Message.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.Threading;
using Shop.API.Test.Infrastructure;
using System.Net.Http.Json;
using Xunit.Abstractions;

namespace Shop.API.Test;

public class SignalRLogConfigurationWebAppFactory : ShopApiConfigurationWebAppFactory, ILoggedContext
{
    private readonly SignalRLogContextWebAppFactory<FixtureLoggerFactoryContext> _signalRFactory = new();

    public SignalRLogConfigurationWebAppFactory() : base("ConnectionStrings:DbContext2", "test_ci_db_signalr", httpPort:8052, httpsPort : 8053)
    {
        _signalRFactory.CreateClient();
    }

    public FixtureLoggerFactoryContext FixtureLoggingContext { get; } = new FixtureLoggerFactoryContext();

    FixtureLogContext ILoggedContext.FixtureLoggingContext => FixtureLoggingContext;

    private bool _signalRInjected = false;

    internal TestServer SignalRTestServer => _signalRFactory.Server;

    protected override void ConfigureWebHostBuilderContext(WebHostBuilderContext context, IServiceCollection services)
    {
        base.ConfigureWebHostBuilderContext(context, services);

        //todo
        if (!_signalRInjected)
        {
            services.SetSignalRHubTestAckSender(_signalRFactory.Server, ["events"]);
            _signalRInjected = true;
        }
    }

    internal void SubscribeSignalRLogMessage(LogMessage logMessage)
    {
        _signalRFactory.FixtureLoggingContext.LoggedMessage += logMessage;
    }

    internal void UnsubscribeSignalRLogMessage(LogMessage logMessage)
    {
        _signalRFactory.FixtureLoggingContext.LoggedMessage -= logMessage;
    }

    public override async ValueTask DisposeAsync()
    {
        await _signalRFactory.DisposeAsync();
        await base.DisposeAsync();
    }
}

public class ShopAPISignalRIntegrationTest : LoggedContextTestFixture<SignalRLogConfigurationWebAppFactory, ShopAPIProgram> //, IAsyncLifetime
{
    public ShopAPISignalRIntegrationTest(SignalRLogConfigurationWebAppFactory webAppFactory, ITestOutputHelper outputHelper) 
        : base(webAppFactory, outputHelper) //, IAsyncLifetime
    {
        WebAppFactory.SubscribeSignalRLogMessage(Log);
    }    

    [Fact]
    public async Task LogInfoAckSendMessageOnCreateShopAsync()
    {
        var shop = new ShopImport.Product.Data.Shop() { Name = "TestShopNew", Url = "https://testshopnew" };

        IAcknowlegefulMessageSender? testMessageSender = null;
        
        var shopCreatedAutoResetEvent = new AsyncAutoResetEvent();
        string messageId = "";
        bool shopCreated = false;
        async Task shopCreatedAckAsync(object sender, AcknowlegeEventArgs e)
        {
            Assert.Equal(messageId, e.RequestId);
            shopCreated = true;
            shopCreatedAutoResetEvent.Set();
        }            

        try
        {
            var shopAPIHttpClient = WebAppFactory.GetHostHttpClient();

            async Task shopCreatedAsync(string msgId, ShopImport.Product.Data.Shop shop)
            {
                messageId = msgId;                
            }
            using var cancellationTokenSource = new CancellationTokenSource();
            await using var testMessageReceiver = SignalRHelper.CreateTestSignalRMessageHubAckReceiver(WebAppFactory.Services, WebAppFactory.SignalRTestServer, "events");
            await testMessageReceiver.Start();
            await testMessageReceiver.On<ShopImport.Product.Data.Shop>(ShopImport.Messages.Common.Messages.ShopCreated, shopCreatedAsync);

            testMessageSender = WebAppFactory.Services.GetRequiredService<IAcknowlegefulMessageSender>();
            testMessageSender.AcknowlegeCallbackAsync += shopCreatedAckAsync;

            cancellationTokenSource.CancelAfter(5000);
            var response = await shopAPIHttpClient.PutAsJsonAsync($"api/Shop", shop);
            Assert.True(response.IsSuccessStatusCode);

            if (!shopCreated)
                await shopCreatedAutoResetEvent.WaitAsync(cancellationTokenSource.Token);

            Assert.True(!string.IsNullOrEmpty(messageId));
        }
        catch
        {
            OutputErrors();
            OutputWarnings();

            throw;
        }
        finally
        {
            if (testMessageSender != null)
            {
                testMessageSender.AcknowlegeCallbackAsync -= shopCreatedAckAsync;
                await testMessageSender.DisposeAsync();
            }
            await WebAppFactory.ResetDatabaseIfAvailableAsync();
        }
    }

    [Fact]
    public async Task LogErrorSendMessageOnCreateInvalidShopAsync()
    {
        var shop = new ShopImport.Product.Data.Shop() { Name = "TestShopNew", Url = "https://testshopnew", Id = 1 };

        try
        {
           var shopAPIHttpClient = WebAppFactory.GetHostHttpClient();
            var response = await shopAPIHttpClient.PutAsJsonAsync($"api/Shop", shop);

            Assert.False(response.IsSuccessStatusCode);
            Assert.Empty(LogMessages.Where(m => m.CategoryName.Contains(typeof(LogHubFilter).Name) && m.LogLevel == LogLevel.Information));
        }
        catch
        {
            OutputErrors();
            OutputWarnings();

            throw;
        }
        finally
        {
            await WebAppFactory.ResetDatabaseIfAvailableAsync();
        }
    }

    public override void Dispose()
    {
        WebAppFactory.UnsubscribeSignalRLogMessage(Log);

        base.Dispose();
    }
}