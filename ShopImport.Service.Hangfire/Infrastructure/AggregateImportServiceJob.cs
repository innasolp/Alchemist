using Hangfire.AggregateJobs;
using Import.Interfaces;


namespace ShopImport.Service.Hangfire.Infrastructure;

internal class AggregateImportServiceJob : ImportServiceJob, ISourceItemListenerJob<IImportServiceJob>, IDisposable
{
    private readonly Dictionary<Guid, IImportServiceJob> _importServiceJobs = [];

    private readonly IAggregateImportService _aggregateImportService;

    public override IService ImportService => _aggregateImportService;

    public override int SourceId { get; }

    protected override bool IsAggregate => true;

    public AggregateImportServiceJob(
        IAggregateImportService importService,
        int sourceId,
        Guid id,
        JobExecuteOptions? jobExecuteOptions = null)
        : base(id, null, jobExecuteOptions)
    {
        SourceId = sourceId;
        _aggregateImportService = importService;
        _aggregateImportService.ConnectedAsync += AggregateImportServiceConnectedAsync;
    }

    private async Task AggregateImportServiceConnectedAsync(object sender, ConnectedAsyncEventArgs eventArgs)
    {
        if (sender is not IAggregateImportService aggregateImportService) return;

        if (!eventArgs.Connected)
        {
            var children = _importServiceJobs.ToDictionary();
            foreach (var childJob in children)
                await RemoveChildJob(childJob.Value);
        }
    }

    private void InitializeImportServiceJobs()
    {
        var services = _aggregateImportService.GetImportServices();
        foreach (var service in services)
        {
            //TODO
        }
    }

    private async Task ChildServiceConnectedAsync(object sender, ConnectedAsyncEventArgs eventArgs)
    {
        if (sender is not IService importService) return;

        if (!eventArgs.Connected || eventArgs.CancellationToken.IsCancellationRequested)
        {
            var serviceJob = _importServiceJobs.FirstOrDefault(x => x.Value.ImportService.Name == importService.Name);
            if (serviceJob.Value == null) return;

            await RemoveChildJob(serviceJob.Value);
        }
    }

    private async Task RemoveChildJob(IImportServiceJob childJob)
    {
        await _aggregateImportService.TryRemove(childJob.ImportService);

        childJob.ImportService.ConnectedAsync -= ChildServiceConnectedAsync;

        _importServiceJobs.Remove(childJob.Id);
    }

    private async Task OnExecuteService(IService importService, CancellationToken cancellationToken)
    {
        //todo
    }

    protected override Task<IReadOnlyDictionary<Guid, IImportServiceJob>> GetExecutionServiceJobs()
    {
        if (_importServiceJobs.Count == 0)
        {
            InitializeImportServiceJobs();

        }

        IDictionary<Guid, IImportServiceJob> result = new Dictionary<Guid, IImportServiceJob>
        {
            { Id, this }
        };

        foreach (var serviceJob in _importServiceJobs)
            result.Add(serviceJob.Key, serviceJob.Value);

        return Task.FromResult((IReadOnlyDictionary<Guid, IImportServiceJob>)result);
    }

    public void Dispose()
    {
        _aggregateImportService.ConnectedAsync -= AggregateImportServiceConnectedAsync;
        foreach (var childJob in _importServiceJobs)
            childJob.Value.ImportService.ConnectedAsync -= ChildServiceConnectedAsync;
    }

    IImportServiceJob ISourceItemListenerJob<IImportServiceJob>.AddSource(IImportServiceJob message)
    {
        return AddNewImportServiceJob(message);
    }

    private IImportServiceJob AddNewImportServiceJob(IImportServiceJob importServiceJob)//TImportSource source)
    {
        //var importServiceJob = new SingleImportServiceJob(service);

        _importServiceJobs.Add(importServiceJob.Id, importServiceJob);

        _aggregateImportService.Enqueue(importServiceJob.ImportService);

        importServiceJob.ImportService.ConnectedAsync += ChildServiceConnectedAsync;

        return importServiceJob;
    }
}