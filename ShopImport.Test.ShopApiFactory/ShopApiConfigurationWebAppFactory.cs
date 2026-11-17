using ShopImport.Product.Data;
using ShopImport.Test.DBApiWebAppFactory.Configuration;
using ShopImport.Test.Log;
using ShopImport.Test.Server.Fixtures;
using ShopImport.Test.SignalRWebAppFactory;
using Autofac;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Test.DbContainer.Abstractions;
using Xunit;

namespace ShopImport.Test.ShopApiFactory;


public class ShopApiConfigurationWebAppFactory<TTestDbContainer, TDbRespawner, TDbHelper> : TestWebAppKestrelFactory<ShopAPIProgram>, IAsyncLifetime
    where TTestDbContainer : class, ITestDbContainer, new()
    where TDbRespawner : class, IDatabaseRespawner, new()
    where TDbHelper : class, IDbHelper, new()
{
    private readonly TestServer _signalRServer;

    private readonly DbConfigurationContainerWebAppInterceptor<AlchemyContext, TTestDbContainer, TDbRespawner, TDbHelper> _dbInterceptor;

    public FixtureLoggerFactoryContext FixtureLoggingContext { get; } = new FixtureLoggerFactoryContext();

    private readonly List<Product.Data.Shop> _initialShops = [];

    public event Action<IServiceCollection>? Configure;

    public event Action<ContainerBuilder>? ConfigureContainer;

    public ShopApiConfigurationWebAppFactory(string connectionStringSection, string database, int dbPort, string user, string password,
    int httpPort,
    int httpsPort,
    TestServer signalRServer,
     TTestDbContainer? testDbContainer = null,
     TDbRespawner? dbRespawner = null,
     TDbHelper? dbChecker = null,
     Action<AlchemyContext>? fillTestData = null) : base
    (httpPort, httpsPort)
    {
        _signalRServer = signalRServer;

        _dbInterceptor = new DbConfigurationContainerWebAppInterceptor<AlchemyContext, TTestDbContainer, TDbRespawner, TDbHelper>(this,this,
            connectionStringSection, 
            database,
            user, 
            password,
            dbPort,
            testDbContainer,
            dbRespawner,
            dbChecker,
            fillTestData ?? FillTestData);
    }
    
    protected virtual void FillTestData(AlchemyContext dbContext)
    {
        _initialShops.AddRange(ShopTestRepository.CreateShopsTestData(4));
        _initialShops.ForEach(s => dbContext.Shops.Add(s));
        dbContext.SaveChanges();
    }

    protected override void ConfigureWebHostBuilderContext(WebHostBuilderContext context, IServiceCollection services)
    {
        base.ConfigureWebHostBuilderContext(context, services);

        Configure?.Invoke(services);

        services.SetSignalRHubTestSender(_signalRServer, ["events"]);

        FixtureLoggingContext.ConfigureServices(services);
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureContainer<ContainerBuilder>(containerBuilder =>
        {
            ConfigureContainer?.Invoke(containerBuilder);
        });

        return base.CreateHost(builder);
    }

    public Task InitializeAsync()
    {
        return _dbInterceptor.InitializeAsync();
    }

    Task IAsyncLifetime.DisposeAsync()
    {
        return _dbInterceptor.DisposeAsync();
    }

    public Task ResetDatabaseIfAvailableAsync()
    {
        return _dbInterceptor.ResetDatabaseIfAvailableAsync();
    }
}