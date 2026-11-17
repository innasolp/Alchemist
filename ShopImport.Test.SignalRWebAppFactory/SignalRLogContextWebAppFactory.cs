using ShopImport.Product.SignalR;
using ShopImport.Test.Log;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

namespace ShopImport.Test.SignalRWebAppFactory;

public class SignalRLogContextWebAppFactory <TLogContext>: WebApplicationFactory<Startup>
    where TLogContext: FixtureLogContext, new()
{
    public TLogContext FixtureLoggingContext { get; } = new TLogContext();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(FixtureLoggingContext.ConfigureServices);
    }
}