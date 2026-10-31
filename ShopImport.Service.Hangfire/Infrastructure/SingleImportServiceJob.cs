using Hangfire.AggregateJobs;
using Import.Interfaces;

namespace ShopImport.Service.Hangfire.Infrastructure;

internal class SingleImportServiceJob(IService importService,
    Guid id,
    int sourceId,
    Guid? parentId = null,
    JobExecuteOptions? jobExecuteOptions = null) : ImportServiceJob(id, parentId, jobExecuteOptions)   
{
    public override IService ImportService { get; } = importService;

    public override int SourceId => sourceId;

    protected override bool IsAggregate => false;
}