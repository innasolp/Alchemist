using Microsoft.Extensions.Hosting;

namespace ShopImport.Test.Server.Fixtures;

public interface IWebHostConfigure : IWebHostBuilderConfigure
{
    event Action<IHost> ConfigureHost;
}