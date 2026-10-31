using Db.Infrastructure;
using Import.Factory.Interfaces;
using Import.Factory.Service;
using Import.Interfaces;
using Import.Settings.Interfaces;
using System.Xml.Linq;

namespace Import.Service.Infrastructure.Handlers;

public sealed class AddImportServiceCommandHandler(IServiceManager serviceManager,
    IEntityEventPublisher publisher,
    IImportServiceFactory serviceFactory,
    IAggregateServiceFactory aggregateServiceFactory)
    : ICommandHandler<AddImportServiceCommand, Guid>
{
    private readonly IServiceManager _serviceManager = serviceManager;

    private readonly IEntityEventPublisher _publisher = publisher;

    private readonly IImportServiceFactory _serviceFactory = serviceFactory;

    private readonly IAggregateServiceFactory _aggregateServiceFactory = aggregateServiceFactory;

    private const string IsAggregate = "IsAggregate";

    public async Task<Guid> Handle(AddImportServiceCommand request, CancellationToken cancellationToken = default)
    {
        var importService = request.ImportSettingsProvider.TryGet<bool>(request.ImportSettings, IsAggregate, out var isAggregate)
            && isAggregate ?
                request.Source is ISplittableImportSource splittableImportSource
                    ? _aggregateServiceFactory.Create(request.Name, splittableImportSource, request.ImportSettingsProvider, request.ImportSettings)
                    : _aggregateServiceFactory.Create(request.Name, request.Source, request.ImportSettingsProvider, request.ImportSettings, [])
             : _serviceFactory.Create(request.Name, request.Source, request.ImportSettingsProvider, request.ImportSettings);


        var (guid, service) = await _serviceManager.AddImportService(request.Name, importService, request.Source!, cancellationToken);

        if (service is not null)
            await _publisher.Publish<ServiceMessage, ServiceCreatedEvent>(new ServiceCreatedEvent(new ServiceMessage(guid, service.Name)), cancellationToken);

        return guid;
    }
}