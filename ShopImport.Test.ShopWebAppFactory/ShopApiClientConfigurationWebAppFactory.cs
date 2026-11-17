using ShopImport.Product.Data;
using ShopImport.Test.Server.Fixtures;
using ShopImport.Test.ShopApiFactory;
using Microsoft.AspNetCore.TestHost;
using Test.DbContainer.Abstractions;

namespace ShopImport.Test.ShopWebAppFactory;

public class ShopApiClientConfigurationWebAppFactory<TTestDbContainer, TDbRespawner, TDbChecker>
    (bool isApi,
    int httpPort,
    int httpsPort, 
    int shopAPIHttpPort,
    int shopAPIHttpsPort, 
    TestServer signalRTestServer,
    string shopDbConnectionStringSection = "ConnectionStrings:DbContext",
    string shopDatabase = "alchemy",
    Action<AlchemyContext>? fillTestData = null) 
    : ShopApiClientWebAppFactory(isApi, httpPort, httpsPort, shopAPIHttpPort, shopAPIHttpsPort, signalRTestServer)
    where TTestDbContainer : class, ITestDbContainer, new()
    where TDbRespawner : class, IDatabaseRespawner, new()
    where TDbChecker : class, IDbChecker, new()
{
    protected override TestHostServerWebAppFactory<ShopAPIProgram> CreateShopApiFactory(int shopAPIHttpPort, int shopAPIHttpsPort, TestServer signalRTestServer)
    {
        return ShopApiHelper.CreateShopApiWebAppFactory<TTestDbContainer, TDbRespawner, TDbChecker>(shopDbConnectionStringSection,
           shopDatabase,
           shopAPIHttpPort,
           shopAPIHttpsPort,
           signalRTestServer,
           fillTestData : fillTestData);
    }

    public Task ResetDatabaseAsync()
    {
        return ShopApiFactory is ShopApiConfigurationWebAppFactory<TTestDbContainer, TDbRespawner, TDbChecker> shopApiContainerFactory
            ? shopApiContainerFactory.ResetDatabaseIfAvailableAsync()
            : Task.CompletedTask;
    }
}