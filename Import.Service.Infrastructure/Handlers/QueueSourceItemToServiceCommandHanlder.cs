using Db.Infrastructure;
using Import.Factory.Service;
using Import.Service.Infrastructure;
using Import.Settings.Interfaces;

public class QueueSourceItemToServiceCommandHandler(IAggregateServiceManager serviceManager,
    IEntityEventPublisher publisher,
    IImportServiceFactory serviceFactory,
    IImportSettingsProvider importSettingsProvider)
    : ICommandHandler<QueueSourceItemToServiceCommand, (Guid ParentGuid, Guid ServiceGuid)>
{
    public async Task<(Guid ParentGuid, Guid ServiceGuid)> Handle(QueueSourceItemToServiceCommand command, CancellationToken cancellationToken = default)
    {
        var serviceItem = serviceFactory.Create(command.Name,
         command.SourceItem,
         importSettingsProvider,
          command.ImportSettings);

        var (success, parentGuid, serviceGuid) = await serviceManager.AddSourceItemService(command.Name,
        serviceItem,
        command.SourceItem.Id,
        importSettingsProvider,
        command.ImportSettings,
        cancellationToken);

        if (serviceGuid != Guid.Empty)
            await publisher.Publish<ServiceItemMessage, ServiceItemQueuedEvent>(
                new ServiceItemQueuedEvent(success,
                new ServiceItemMessage(success, parentGuid, serviceGuid, command.Name)), cancellationToken);

        return (parentGuid, serviceGuid);
    }
}