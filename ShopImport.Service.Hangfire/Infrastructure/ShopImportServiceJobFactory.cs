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
            var childServices = aggregateService.GetImportServices();
            var childJobs = new List<IImportServiceJob>(childServices.Count());
            var childIndex = 0;
            foreach (var childService in childServices)
            {
                var childJobId = GuidGenerator.ToDeterministicGuid(new
                {
                    Name = childService.Service.Name,
                    SourceId = sourceId,
                    ParentId = id,
                    Index = childIndex++
                });
                var childJob = new SingleImportServiceJob(childService.Service,
                    childJobId,
                    sourceId,
                    parentId: id,
                    jobExecuteOptions);

                childJobs.Add(childJob);
            }

            var aggregateImportServiceJob = new AggregateImportServiceJob(aggregateService,
                sourceId,
                id,
                childJobs,
                jobExecuteOptions);
            return aggregateImportServiceJob;
        }
        else
            return new SingleImportServiceJob(importService, id, sourceId, parentId, jobExecuteOptions);
    }
}