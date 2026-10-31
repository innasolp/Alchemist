using Import.Catalog.Product.Interfaces;
using Import.Service.Infrastructure;

namespace Import.Catalog.Service.Infrastructure;

public interface IImportCatalogServiceManager : IServiceManager
{
    Task AddProductCatalogCategory(IProductCatalogCategory productCatalogCategory, CancellationToken cancellationToken);
}