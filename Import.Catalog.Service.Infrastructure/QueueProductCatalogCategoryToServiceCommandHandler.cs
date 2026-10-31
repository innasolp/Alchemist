using Db.Infrastructure;

namespace Import.Catalog.Service.Infrastructure;

internal sealed class QueueProductCatalogCategoryToServiceCommandHandler(IImportCatalogServiceManager serviceRepository) :
    ICommandHandler<QueueProductCatalogCategoryToServicesCommand>
{
    private readonly IImportCatalogServiceManager _serviceRepository = serviceRepository;

    public async Task Handle(QueueProductCatalogCategoryToServicesCommand request, CancellationToken cancellationToken)
    {
        await _serviceRepository.AddProductCatalogCategory(request.ProductCatalogCategory, cancellationToken);
    }
}