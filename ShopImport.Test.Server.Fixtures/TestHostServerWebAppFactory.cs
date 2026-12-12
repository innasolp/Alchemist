using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace ShopImport.Test.Server.Fixtures;

public abstract class TestHostServerWebAppFactory<TEntryPoint> : TestWebAppFactory<TEntryPoint>, IWebHostConfigure
    where TEntryPoint : class
{
    protected IHost? _host;

    public string ServerAddress
    {
        get
        {
            EnsureServer();
            return ClientOptions.BaseAddress.ToString();
        }
    }


    private Action<IHost>? _configureHost;

    event Action<IHost> IWebHostConfigure.ConfigureHost
    {
        add
        {
            _configureHost += value;
        }
        remove
        {
            _configureHost -= value;
        }
    }

    protected void EnsureServer()
    {
        if (_host is null)
        {
            // This forces WebApplicationFactory to bootstrap the server  
            using var _ = CreateDefaultClient();
        }
    }


    protected override IHost CreateHost(IHostBuilder builder)
    {
        var testHost = builder.CreateTestHostUseAddressConfiguration(ConfigureHostAdresses, out _host);

        ClientOptions.BaseAddress = _host.GetBaseAddress();

        ConfigureHost(_host);

        return testHost;
    }

    public override async ValueTask DisposeAsync()
    {
        // CreateHostUseAddressConfiguration создаёт дополнительный реальный Kestrel-хост,
        // который не известен WebApplicationFactory. Его нужно остановить явно, иначе он
        // продолжает работать (фоновые сервисы, outbox) после теста и мешает последующим.
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
            _host = null;
        }

        await base.DisposeAsync();
    }

    protected virtual void ConfigureHostAdresses(IWebHostBuilder builder)
    {
        builder.UseKestrel();
    }

    protected void ConfigureHost(IHost host)
    {
        _configureHost?.Invoke(host);
    }

    public virtual HttpClient GetHostHttpClient()
    {
        var httpClient = CreateClient();
        httpClient.BaseAddress = new Uri(ServerAddress);
        return httpClient;
    }
}