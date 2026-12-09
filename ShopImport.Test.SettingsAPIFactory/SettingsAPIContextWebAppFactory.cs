using ShopImport.Product.Data;
using ShopImport.Product.Data.Postgresql;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShopImport.Test.SignalRWebAppFactory;
using ShopImport.Test.Log;
using ShopImport.Test.DBApiWebAppFactory.Context;

namespace ShopImport.Test.SettingsAPIFactory;

public class SettingsAPIContextWebAppFactory(string connectionString, TestServer signalRServer, int httpPort, int httpsPort, bool ensureDeleted = true) 
    : DbApiAPIKestrelContextContainerWebAppFactory<SettingsAPIProgram, AlchemyContext>(ensureDeleted, httpPort, httpsPort)
{
    private readonly string _connectionString = connectionString;

    private readonly TestServer _signalRServer = signalRServer;

    
    public SettingsAPIContextWebAppFactory(string connectionString, TestServer signalRServer, bool ensureDeleted = true)
        :this(connectionString, signalRServer, 8200, 8201, ensureDeleted) { }

    public FixtureLoggerFactoryContext FixtureLoggingContext { get; } = new FixtureLoggerFactoryContext();    

    protected override IServiceCollection AddDbContext(IServiceCollection services)
    {
        return services.AddAlchemyPostgresContextFactory((sp,optionsBuilder) => optionsBuilder.UseNpgsql(_connectionString));
    }

    protected override void FillTestData(AlchemyContext dbContext)
    {
    }

    protected override void ConfigureWebHostBuilderContext(WebHostBuilderContext context, IServiceCollection services)
    {
        // API регистрирует обычный отправитель как keyed-сервис (ключ — SignalREventUrl),
        // поэтому тестовый отправитель регистрируется под тем же ключом.
        var eventUrl = context.Configuration.GetSection("SignalREventUrl").Get<string>();
        services.SetSignalRHubTestSender(eventUrl!, _signalRServer, "events");

        FixtureLoggingContext.ConfigureServices(services);
    }
}
