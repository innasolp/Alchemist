using Import.Factory.Interfaces;
using Import.Interfaces;
using Import.Settings.Interfaces;

namespace Import.Service.Infrastructure;

public interface IServiceManager
{
    Task<(Guid guid, IService service)> AddImportService(string name, IService importService,
    int sourceId,
    IImportSettingsProvider importSettingsProvider,
    IImportSettings importSettings,
        CancellationToken cancellationToken = default);

    (bool connecting, IService service, Task? startTask) StartService(Guid guid, CancellationToken cancellationToken);

    IEnumerable<(Guid guid, IService service, Task stopTask)> StopAllServicesTask(CancellationToken cancellationToken = default);

    (IService service, Task startTask) StopServiceTask(Guid guid, CancellationToken cancellationToken);
}

public interface IAggregateServiceManager : IServiceManager
{
    Task<(bool success, Guid parentGuid, Guid serviceGuid)> AddSourceItemService(string name,
    IService importService,
    int aggregateSourceId,
    IImportSettingsProvider importSettingsProvider,
    IImportSettings importSettings,
        CancellationToken cancellationToken = default);
}