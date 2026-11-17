using Hangfire.AggregateJobs;
using Import.Interfaces;

namespace ShopImport.Service.Hangfire.Infrastructure;

internal interface IImportServiceJob
{
    IService ImportService { get; }

    public int SourceId { get; }

    Guid Id { get; }

    Guid? ParentId { get; }

    JobExecuteOptions? JobExecuteOptions { get; }

    Task<IReadOnlyDictionary<Guid, IImportServiceJob>> GetExecutionServiceJobs();

    bool IsAggregate { get; }
}