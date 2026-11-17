using ShopImport.Product.Data;
using ShopImport.Product.Data.Postgresql;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopImport.Test.SignalRWebAppFactory;
using Microsoft.AspNetCore.TestHost;
using ShopImport.Test.Log;
using ShopImport.Test.DBApiWebAppFactory.Context;

namespace ShopImport.Test.ShopApiFactory;

public class ShopAPIContextWebAppFactory(string connectionString, TestServer signalRServer, int httpPort, int httpsPort, bool ensureDeleted = true) 
    : DbApiAPIKestrelContextContainerWebAppFactory<ShopAPIProgram, AlchemyContext>(ensureDeleted, httpPort, httpsPort)
{
    private readonly TestServer _signalRServer = signalRServer;

    private readonly string _connectionString = connectionString;

    private readonly List<Product.Data.Shop> _initialShops = [];
   
    public ShopAPIContextWebAppFactory(string connectionString, TestServer signalRServer, bool ensureDeleted = true)
        : this(connectionString, signalRServer, 8050, 8051, ensureDeleted) { }

    public FixtureLoggerFactoryContext FixtureLoggingContext   { get; } = new FixtureLoggerFactoryContext();

    protected override void FillTestData(AlchemyContext dbContext)
    {
        _initialShops.AddRange(ShopTestRepository.CreateShopsTestData(4));
        _initialShops.ForEach(s => dbContext.Shops.Add(s));
        dbContext.SaveChanges();
    }

    protected override IServiceCollection AddDbContext(IServiceCollection services)
    {
        return services.AddAlchemyPostgresContextFactory((sp,optionsBuilder) => optionsBuilder.UseNpgsql(_connectionString));
    }

    protected override void ConfigureWebHostBuilderContext(WebHostBuilderContext context, IServiceCollection services)
    {
        services.SetSignalRHubTestSender(_signalRServer, ["events"]);

        FixtureLoggingContext.ConfigureServices(services);
    }
}

