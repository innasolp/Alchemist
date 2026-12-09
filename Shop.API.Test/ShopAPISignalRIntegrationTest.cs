using ShopImport.Product.SignalR;
using ShopImport.Test.Log;
using ShopImport.Test.Server.Fixtures;
using ShopImport.Test.SignalRWebAppFactory;
using Message.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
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

    /// <summary>Key under which the plain (events) sender is registered in the API.</summary>
    public string? EventsUrl { get; private set; }

    /// <summary>Key under which the acknowledgeful (ack events) sender is registered in the API.</summary>
    public string? AckEventUrl { get; private set; }

    protected override void ConfigureWebHostBuilderContext(WebHostBuilderContext context, IServiceCollection services)
    {
        base.ConfigureWebHostBuilderContext(context, services);

        // The API now registers keyed senders - one keyed HubConnection + keyed sender per
        // SignalR url (SignalREventUrl / SignalRAckEventUrl). The keys are the configured urls,
        // so read them from the very same configuration the API uses.
        EventsUrl = context.Configuration.GetSection("SignalREventUrl").Get<string>();
        AckEventUrl = context.Configuration.GetSection("SignalRAckEventUrl").Get<string>();

        // TestWebAppKestrelFactory.CreateHost builds two hosts (a TestServer one and a real
        // Kestrel one) and starts both, so this runs twice. Only inject the test senders into
        // the first (TestServer) host - the one whose IServiceProvider the test uses. Otherwise
        // the second host's outbox would process the same message again through a second set of
        // test senders and produce a duplicate acknowledgement with a different message id.
        if (!_signalRInjected)
        {
            // Replace both keyed senders with test senders that own dedicated HubConnections to
            // the in-memory test hub. Using the non-keyed overloads here would remove the keyed
            // HubConnection registered by the API, so the keyed IMessageSender /
            // IAcknowlegefulMessageSender could no longer be activated.
            services.SetSignalRHubTestSender(EventsUrl!, _signalRFactory.Server, "events");
            services.SetSignalRHubTestAckSender(AckEventUrl!, _signalRFactory.Server, "ackevents");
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

        IAcknowlegefulMessageSender? testMessageAckSender = null;
        
        var shopCreatedAutoResetEvent = new AsyncAutoResetEvent();
        string messageId = "";
        string ackRequestId = "";
        bool shopCreated = false;
        Task shopCreatedAckAsync(object sender, AcknowlegeEventArgs e)
        {
            ackRequestId = e.RequestId;
            shopCreated = true;
            shopCreatedAutoResetEvent.Set();
            return Task.CompletedTask;
        }

        try
        {
            var shopAPIHttpClient = WebAppFactory.GetHostHttpClient();

            async Task shopCreatedAsync(string msgId, ShopImport.Product.Data.Shop shop)
            {
                messageId = msgId;                
            }
            using var cancellationTokenSource = new CancellationTokenSource();
            // The acknowledgeful sender is keyed by SignalRAckEventUrl and connects to the
            // "ackevents" hub, so the receiver must join the acknowledgement group on that same
            // hub for the acknowledgement round-trip (and the AcknowlegeCallbackAsync event) to fire.
            await using var testMessageAckReceiver = SignalRHelper.CreateTestSignalRMessageHubAckReceiver(WebAppFactory.Services, WebAppFactory.SignalRTestServer, "ackevents");
            await testMessageAckReceiver.Start();
            await testMessageAckReceiver.On<ShopImport.Product.Data.Shop>(ShopImport.Messages.Common.Messages.ShopCreated, shopCreatedAsync);

            testMessageAckSender = WebAppFactory.Services.GetRequiredKeyedService<IAcknowlegefulMessageSender>(WebAppFactory.AckEventUrl);
            testMessageAckSender.AcknowlegeCallbackAsync += shopCreatedAckAsync;

            // The ack message is delivered asynchronously through the outbox background
            // service, which polls for new messages every 5 seconds by default. The wait
            // timeout must exceed that polling interval to avoid a false failure.
            cancellationTokenSource.CancelAfter(10000);
            var response = await shopAPIHttpClient.PutAsJsonAsync($"api/Shop", shop);
            Assert.True(response.IsSuccessStatusCode);

            if (!shopCreated)
                await shopCreatedAutoResetEvent.WaitAsync(cancellationTokenSource.Token);

            Assert.True(!string.IsNullOrEmpty(messageId));
            Assert.Equal(messageId, ackRequestId);
        }
        catch
        {
            OutputErrors();
            OutputWarnings();

            throw;
        }
        finally
        {
            if (testMessageAckSender != null)
            {
                testMessageAckSender.AcknowlegeCallbackAsync -= shopCreatedAckAsync;
                await testMessageAckSender.DisposeAsync();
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