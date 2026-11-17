using ShopImport.Product.Data;
using ShopImport.Test.DBApiWebAppFactory.Configuration;
using ShopImport.Test.Server.Fixtures;
using Autofac;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Test.PostgresqlTestContainer;

namespace ShopImport.Product.Import.DBService.Test;

public class GrpcServiceWebAppFactory : TestWebAppKestrelFactory<GrpcServiceProgramm>, IAsyncLifetime
{
    private readonly DbConfigurationContainerWebAppInterceptor<AlchemyContext, PostgresqlTestDbContainer, PostgresDbRespawner, PostgresDbHelper> _dbInterceptor;

    public event Action<IServiceCollection>? ConfigureServices;

    public event Action<ContainerBuilder>? ConfigureContainer;

    public GrpcServiceWebAppFactory(string database, int httpPort = 8070, int httpsPort = 8071) : base(httpPort, httpsPort)
    {
        _dbInterceptor = new DbConfigurationContainerWebAppInterceptor<AlchemyContext, PostgresqlTestDbContainer, PostgresDbRespawner, PostgresDbHelper>
            (this, this, "ConnectionStrings:DbContext2", database, "postgres", "P@ssw0rd", 5432);
    }
    protected override void ConfigureWebHostBuilderContext(WebHostBuilderContext context, IServiceCollection services)
    {
        base.ConfigureWebHostBuilderContext(context, services);

        ConfigureServices?.Invoke(services);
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

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureContainer<ContainerBuilder>(containerBuilder =>
        {
            ConfigureContainer?.Invoke(containerBuilder);
        });

        return base.CreateHost(builder);
    }
}