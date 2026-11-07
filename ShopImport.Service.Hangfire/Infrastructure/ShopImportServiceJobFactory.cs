using Hangfire.AggregateJobs;
using Import.Interfaces;

namespace ShopImport.Service.Hangfire.Infrastructure;

internal class ShopImportServiceJobFactory()
    : IImportServiceJobFactory
{
    public IImportServiceJob CreateServiceJob(IService importService,
        int sourceId,
         JobExecuteOptions? jobExecuteOptions = null,
         Guid? parentId = null)
    {
        var obj = new { importService.Name, sourceId };
        var id = GuidGenerator.ToDeterministicGuid(obj);

        if (importService is IAggregateImportService aggregateService)
        {
            return new AggregateImportServiceJob(aggregateService,
                sourceId,
                id,
                jobExecuteOptions);
        }
        else
            return new SingleImportServiceJob(importService, id, sourceId, parentId, jobExecuteOptions);
    }
}