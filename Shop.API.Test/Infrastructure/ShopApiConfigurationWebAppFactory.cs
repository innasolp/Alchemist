using ShopImport.Product.Data;
using ShopImport.Test.DBApiWebAppFactory.Configuration;
using ShopImport.Test.Server.Fixtures;
using Test.PostgresqlTestContainer;

namespace Shop.API.Test.Infrastructure;

public abstract class ShopApiConfigurationWebAppFactory : TestWebAppKestrelFactory<ShopAPIProgram>, IAsyncLifetime
{
    private readonly DbConfigurationContainerWebAppInterceptor<AlchemyContext, PostgresqlTestDbContainer, PostgresDbRespawner, PostgresDbHelper> _dbInterceptor;

    protected ShopApiConfigurationWebAppFactory(string connectionStringSection, 
    string database, 
    int httpPort = 8050,
    int httpsPort = 8051) : base(httpPort, httpsPort)
    {
        _dbInterceptor = new DbConfigurationContainerWebAppInterceptor<AlchemyContext, PostgresqlTestDbContainer, PostgresDbRespawner, PostgresDbHelper>
            (this, this, connectionStringSection, database, "postgres", "P@ssw0rd", 5432, fillTestData : FillTestData);
    }

    public Task InitializeAsync()
    {
        return _dbInterceptor.InitializeAsync();
    }

    protected static void FillTestData(AlchemyContext dbContext)
    {
        dbContext.Shops.Add(new ShopImport.Product.Data.Shop { Name = "TestShop", Url = "https://testshop1" });
        dbContext.SaveChanges();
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