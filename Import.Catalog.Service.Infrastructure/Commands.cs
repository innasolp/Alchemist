using Db.Infrastructure;
using Import.Catalog.Product.Interfaces;

namespace Import.Catalog.Service.Infrastructure;

public record QueueProductCatalogCategoryToServicesCommand(IProductCatalogCategory ProductCatalogCategory) : ICommand;
