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
            var aggregateImportServiceJob = new AggregateImportServiceJob(aggregateService,
                sourceId,
                id,
                jobExecuteOptions);

            if (aggregateImportServiceJob is ISourceItemListenerJob<IImportServiceJob> sourceItemListenerJob)
            {

                var childServices = aggregateService.GetImportServices();
                foreach (var childService in childServices)
                {
                    var childJobId = GuidGenerator.ToDeterministicGuid(new { childService.Service.Name, sourceId });
                    var childJob = new SingleImportServiceJob(childService.Service,
                     childJobId,
                     sourceId,
                     parentId: id,
                     jobExecuteOptions);
                     
                    sourceItemListenerJob.AddSource(childJob);
                }
            }

            return aggregateImportServiceJob;
        }
        else
            return new SingleImportServiceJob(importService, id, sourceId, parentId, jobExecuteOptions);
    }
}