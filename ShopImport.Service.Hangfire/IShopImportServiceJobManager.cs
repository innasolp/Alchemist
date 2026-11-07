using Import.Catalog.Service.Infrastructure;
using Import.Service.Infrastructure;
using Import.Settings.Interfaces;

namespace ShopImport.Service.Hangfire;

public interface IShopImportServiceJobManager : IAggregateServiceManager, IHagfireServiceJobManager
{
}