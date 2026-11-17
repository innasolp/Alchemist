using Hangfire.AggregateJobs;
using Import.Interfaces;

namespace ShopImport.Service.Hangfire.Infrastructure;

internal interface IImportServiceJobFactory
{
    IImportServiceJob CreateServiceJob(IService importService,
        int sourceId,
         JobExecuteOptions? jobExecuteOptions = null,
         //bool isAggregate = false,
         Guid? parentId = null);
}