using ShopImport.Product.Data;
using ShopImport.Test.DBApiWebAppFactory.Configuration;
using ShopImport.Test.Log;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Test.DbContainer.Abstractions;
using ShopImport.Test.SignalRWebAppFactory;
using ShopImport.Test.Server.Fixtures;
using Xunit;

namespace ShopImport.Test.SettingsAPIFactory;

public class SettingsApiConfigurationWebAppFactory<TTestDbContainer, TDbRespawner, TDbHelper> : TestWebAppKestrelFactory<SettingsAPIProgram>, IAsyncLifetime
    where TTestDbContainer : class, ITestDbContainer, new()
    where TDbRespawner : class, IDatabaseRespawner, new()
    where TDbHelper : class, IDbHelper, new()
{
    private readonly TestServer _signalRServer;

    private readonly DbConfigurationContainerWebAppInterceptor<AlchemyContext, TTestDbContainer, TDbRespawner, TDbHelper> _dbInterceptor;

    public SettingsApiConfigurationWebAppFactory(string connectionStringSection, string database, int dbPort, string user, string password, int httpPort, int httpsPort, 
        TestServer signalRServer, 
        TTestDbContainer? testDbContainer = null,
        TDbRespawner? dbRespawner = null,
        TDbHelper? dbChecker = null,
        Action<AlchemyContext>? fillTestData = null) 
        : base(httpPort, httpsPort)
    {
        _signalRServer = signalRServer;

        _dbInterceptor = new DbConfigurationContainerWebAppInterceptor<AlchemyContext, TTestDbContainer, TDbRespawner, TDbHelper>(this, this,
            connectionStringSection, 
            database, 
            user, 
            password, 
            dbPort, 
            testDbContainer, 
            dbRespawner,
            dbChecker,
            fillTestData);
    }

    public FixtureLoggerFactoryContext FixtureLoggingContext { get; } = new FixtureLoggerFactoryContext();

    public Task InitializeAsync()
    {
        return _dbInterceptor.InitializeAsync();
    }

    protected override void ConfigureWebHostBuilderContext(WebHostBuilderContext context, IServiceCollection services)
    {
        base.ConfigureWebHostBuilderContext(context, services);

        // API регистрирует acknowledgeful-отправитель как keyed-сервис (ключ — SignalRAckEventUrl),
        // поэтому тестовый отправитель должен быть зарегистрирован под тем же ключом,
        // иначе keyed-обработчики (AddKeyedCallbackBackgroundMessageHandlers) разрешат
        // production-отправитель и попытаются подключиться к реальному хабу.
        var ackEventUrl = context.Configuration.GetSection("SignalRAckEventUrl").Get<string>();
        services.SetSignalRHubTestAckSender(ackEventUrl!, _signalRServer, "ackevents");

        FixtureLoggingContext.ConfigureServices(services);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _dbInterceptor.DisposeAsync();

        // Останавливаем сам хост (TestServer + реальный Kestrel), иначе его фоновые
        // сервисы (outbox-процессор) продолжают работать после теста.
        await DisposeAsync();
    }

    public Task ResetDatabaseIfAvailableAsync()
    {
        return _dbInterceptor.ResetDatabaseIfAvailableAsync();
    }
}