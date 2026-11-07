using Import.Catalog.Product.Interfaces;
using Hangfire;
using Hangfire.AggregateJobs;
using Hangfire.AggregateJobs.ChildJobStorages;
using Hangfire.Server;
using Import.Factory.Interfaces;
using Import.Interfaces;
using Import.Service.Infrastructure;
using Import.Settings.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using ShopImport.Service.Hangfire.Infrastructure;
using System.Collections.Concurrent;

namespace ShopImport.Service.Hangfire;

internal class HangfireShopImportServiceManager(IImportServiceJobFactory importServiceJobFactory,
    IJobExecuteManager jobExecuteManager,
    AggregateServerSettings aggregateServerSettings,
    IEnumerable<IChildJobEnricher<IImportServiceJob>> childJobEnrichers,
    IServiceScopeFactory serviceScopeFactory)
    : IShopImportServiceJobManager, IAsyncDisposable
{
    private readonly IImportServiceJobFactory _importServiceJobFactory = importServiceJobFactory;

    private readonly IJobExecuteManager _jobExecuteManager = jobExecuteManager;

    private readonly AggregateServerSettings _aggregateServerSettings = aggregateServerSettings;

    private readonly IEnumerable<IChildJobEnricher<IImportServiceJob>> _childJobEnrichers = childJobEnrichers;

    private readonly ConcurrentDictionary<Guid, IImportServiceJob> _allServiceJobs = [];

    private readonly ConcurrentDictionary<Guid, IImportServiceJob> _coreServiceJobs = [];

    private readonly ConcurrentDictionary<Guid, AsyncEventHandler<ConnectedAsyncEventArgs>> _serviceConnectedHandlers = [];

    private readonly SemaphoreSlim _serviceSemaphoreSlim = new(1);

    public async Task<(Guid guid, IService service)> AddImportService(string name,
    IService service,
    int sourceId,
      IImportSettingsProvider importSettingsProvider,
    IImportSettings importSettings,
        CancellationToken cancellationToken = default)
    {
        await _serviceSemaphoreSlim.WaitAsync(cancellationToken);
        try
        {
            var serviceJob = CreateImportServiceJob(service, sourceId, importSettingsProvider, importSettings);// name, shopImportSettings, shopModel);
            _coreServiceJobs.TryAdd(serviceJob.Id, serviceJob);

            var executionJobs = await serviceJob.GetExecutionServiceJobs();
            executionJobs.ToList().ForEach(j => _allServiceJobs.TryAdd(j.Key, j.Value));

            using var scope = serviceScopeFactory.CreateScope();
            var childJobStorage = scope.ServiceProvider.GetRequiredService<IAggregateJobStorage>();
            var childJobs = await serviceJob.GetСhildJobs();

            var coreJobEntry = await childJobStorage.GetJobEntryByExecutionIdAsync(serviceJob.Id.ToString(), cancellationToken);
            if (coreJobEntry != null)
            {
                foreach (var childJob in childJobs)
                {
                    var childJobEntry = await childJobStorage.GetJobEntryByExecutionIdAsync(childJob.Id.ToString(), cancellationToken);
                    if (childJobEntry != null)
                        continue;

                    await EnqueueChildJobAsync(serviceJob, childJob, cancellationToken);
                }

            }
            else
            {
                await EnqueueCoreServiceJobAsync(serviceJob, childJobs, cancellationToken);
            }

            return (serviceJob.Id, serviceJob.ImportService);
        }
        finally
        {
            _serviceSemaphoreSlim.Release();
        }
    }

    private async Task EnqueueChildJobAsync(IImportServiceJob parentJob, IImportServiceJob childJob, CancellationToken cancellationToken)
    {
        await _jobExecuteManager.EnqueueChild<IHagfireServiceJobManager, IImportServiceJob>(childJob,
                            (jobManager, job) =>
                                    jobManager.Execute(job.Id,
                                    job.ImportService.Name,
                                    false,
                                    parentJob.Id,
                                    null,
                                    cancellationToken,
                                    null),
                                _aggregateServerSettings,
                                parentJob.Id.ToString(),
                                parentJob,
                                childJob.JobExecuteOptions,
                                null,
                                _childJobEnrichers,
                                cancellationToken);
    }

    private async Task EnqueueCoreServiceJobAsync(IImportServiceJob serviceJob, IEnumerable<IImportServiceJob> childJobs, CancellationToken cancellationToken)
    {
        await _jobExecuteManager.Enqueue<IHagfireServiceJobManager, IImportServiceJob>(serviceJob,
                            childJobs,
                            (jobManager, job) =>
                                    jobManager.Execute(job.Id,
                                    job.ImportService.Name,
                                    job.IsAggregate,
                                    job.ParentId,
                                    null,
                                    cancellationToken,
                                    null),
                                _aggregateServerSettings,
                                serviceJob.JobExecuteOptions,
                                null,
                                _childJobEnrichers,
                                cancellationToken);
    }

    private IImportServiceJob CreateImportServiceJob(IService service,
     int sourceId,
     IImportSettingsProvider importSettingsProvider,
     IImportSettings importSettings)
    {
        return importSettingsProvider.TryGetService<JobExecuteOptions>(importSettings, nameof(JobExecuteOptions), out var jobExecutionOptions)

         ? _importServiceJobFactory.CreateServiceJob(service, sourceId, jobExecutionOptions)
         : throw new Exception("No Job Execute Options");
    }

    private void SubscribeServiceToFailedHandler(IImportServiceJob importServiceJob)
    {
        async Task serviceConnectedEventHandler(object sender, ConnectedAsyncEventArgs args)
            => await ImportServiceConnectedAsync(sender, args, importServiceJob.Id);

        if (_serviceConnectedHandlers.TryAdd(importServiceJob.Id, serviceConnectedEventHandler))
            importServiceJob.ImportService.ConnectedAsync += serviceConnectedEventHandler;
    }

    private async Task ImportServiceConnectedAsync(object sender, ConnectedAsyncEventArgs eventArgs, Guid serviceJobId)
    {
        if (sender is not IService importService)
            throw new InvalidOperationException($"Invalid sender type {sender.GetType().Name}. Sender must be assignable to {nameof(IService)}");

        if (!eventArgs.Connected && _allServiceJobs.TryGetValue(serviceJobId, out var importServiceJob))
        {
            var childJobs = GetChildJobs(importServiceJob.Id);

            if (eventArgs.Exception != null)
                await _jobExecuteManager.StopWithFailedState(importServiceJob.Id.ToString(),
                    childJobs.Select(j => j.Value.Id.ToString()),
                    eventArgs.Exception,
                    _aggregateServerSettings,
                    CancellationToken.None);
        }
    }

    private void UnsubscribeServiceFromConnectedHandler(IImportServiceJob serviceJob)
    {
        if (_serviceConnectedHandlers.TryGetValue(serviceJob.Id, out var childConnectedEventHandler))
        {
            serviceJob.ImportService.ConnectedAsync -= childConnectedEventHandler;

            _serviceConnectedHandlers.TryRemove(serviceJob.Id, out var removedEventHandler);
        }
    }


    public (bool connecting, IService service, Task? startTask) StartService(Guid guid, CancellationToken cancellationToken = default)
    {
        var serviceJob = GetCoreServiceJob(guid);
        var connecting = GetCoreServiceJobIsProcessing(guid);

        var startTask = !connecting && !serviceJob.ImportService.Connected
            ? StartService(serviceJob, cancellationToken)
            : Task.CompletedTask;

        return (connecting, serviceJob.ImportService, Task.Run(() => startTask, cancellationToken));
    }

    private async Task StartService(IImportServiceJob serviceJob, CancellationToken cancellationToken)
    {
        var existingChildJobs = GetChildJobs(serviceJob.Id);

        var childJobs = (existingChildJobs.Count == 0)
            ? [.. await serviceJob.GetСhildJobs()]
            : existingChildJobs.Values.ToList();

        await _jobExecuteManager.Execute<IHagfireServiceJobManager, IImportServiceJob>(serviceJob.Id.ToString(),
            childJobs.Select(x => x.Id.ToString()),
            _aggregateServerSettings,
            serviceJob.JobExecuteOptions,
            cancellationToken);
    }

    private static async Task StartServiceAsync(IService importService, CancellationToken cancellationToken)
    {
        var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        try
        {
            await importService.Start(linkedCts.Token);
        }
        finally
        {
            linkedCts.Dispose();
        }
    }

    private bool GetCoreServiceJobIsProcessing(Guid guid)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var childJobStorage = scope.ServiceProvider.GetRequiredService<IAggregateJobStorage>();

        var jobEntry = childJobStorage.GetJobEntryByExecutionId(guid.ToString());
        return jobEntry?.Status == JobStatus.Processing;
    }

    private IImportServiceJob GetCoreServiceJob(Guid guid)
    {
        return !_coreServiceJobs.TryGetValue(guid, out var serviceJob)
            ? throw new InvalidOperationException($"Service with id {guid} not found.")
            : serviceJob;
    }

    private List<IImportServiceJob> GetExecutingServiceJobs(Guid coreJobGuid)
    {
        return [.. _allServiceJobs.Where(j => j.Key == coreJobGuid || j.Value.ParentId == coreJobGuid).Select(j => j.Value)];
    }

    public (IService service, Task startTask) StopServiceTask(Guid guid, CancellationToken cancellationToken)
    {
        var serviceJob = GetCoreServiceJob(guid);

        return (serviceJob.ImportService, StopServiceAsync(serviceJob, cancellationToken));
    }

    public IEnumerable<(Guid guid, IService service, Task stopTask)> StopAllServicesTask(CancellationToken cancellationToken)
    {
        return _allServiceJobs.Select(si => (si.Key, si.Value.ImportService, StopServiceAsync(si.Value, cancellationToken)));
    }

    private Task StopServiceAsync(IImportServiceJob serviceJob, CancellationToken cancellationToken)
    {
        var executingTasks = GetExecutingServiceJobs(serviceJob.Id).Select(e => e.ImportService.Stop(cancellationToken));
        return Task.WhenAll(executingTasks);
    }

    async Task IHagfireServiceJobManager.Execute(Guid id,
        string displayName,
        bool isAggregate = false,
        Guid? parentId = null,
        IJobCancellationToken? jobCancellationToken = null,
        CancellationToken cancellationToken = default,
        PerformContext? performContext = null)
    {
        var retryPolicy = Policy
        .HandleResult<(bool loaded, IImportServiceJob? serviceJob)>((result) => !result.loaded || result.serviceJob is null)
        .WaitAndRetryAsync(
            retryCount: 5,
            sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(10 * (retryAttempt + 1)));

        var (loaded, serviceJob) = await retryPolicy.ExecuteAsync(() => LoadServiceJobAsync(id, parentId, displayName, cancellationToken));

        if (!loaded)
            throw new NotLoadedException($"Service {displayName} job {id} has not loaded.");

        using var linkedTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken,
            jobCancellationToken?.ShutdownToken ?? default,
            performContext?.CancellationToken.ShutdownToken ?? default);

        try
        {
            SubscribeServiceToFailedHandler(serviceJob);

            await StartServiceAsync(serviceJob.ImportService, linkedTokenSource.Token);
        }
        finally
        {
            if (jobCancellationToken?.ShutdownToken.IsCancellationRequested == true)
                await RemoveJobWithChildrenAsync(serviceJob, !cancellationToken.IsCancellationRequested ? cancellationToken : default);
            else
                UnsubscribeServiceFromConnectedHandler(serviceJob);
        }
    }

    private async Task<(bool loaded, IImportServiceJob? serviceJob)> LoadServiceJobAsync(Guid id, Guid? parentId, string displayName, CancellationToken cancellationToken)
    {
        if (!_allServiceJobs.TryGetValue(id, out var serviceJob) ||
            (parentId is not null && !_allServiceJobs.TryGetValue(parentId.Value, out var _)))
        {
            using var scope = serviceScopeFactory.CreateScope();
            var childJobStorage = scope.ServiceProvider.GetRequiredService<IAggregateJobStorage>();

            var jobEntry = await childJobStorage.GetJobEntryByExecutionIdAsync(id.ToString(), cancellationToken);

            if (jobEntry?.Status == JobStatus.Deleted)
                throw new JobDeletedException($"Job {id} {displayName} is deleted.");

            return (false, default);
        }

        return (true, serviceJob);
    }

    private async Task RemoveJobWithChildrenAsync(IImportServiceJob deletedServiceJob, CancellationToken cancellationToken = default)
    {
        await _jobExecuteManager.Delete(deletedServiceJob.Id.ToString(), cancellationToken);

        UnsubscribeServiceFromConnectedHandler(deletedServiceJob);

        var childJobs = GetChildJobs(deletedServiceJob.Id);
        foreach (var childJob in childJobs)
        {
            UnsubscribeServiceFromConnectedHandler(childJob.Value);

            await _jobExecuteManager.Delete(childJob.Value.Id.ToString(), cancellationToken);
        }
    }

    private IReadOnlyDictionary<Guid, IImportServiceJob> GetChildJobs(Guid parentId)
    {
        return _allServiceJobs.Where(j => j.Value.ParentId == parentId).ToDictionary();
    }

    private static void ReleaseSemaphoreIfNeed(SemaphoreSlim semaphoreSlim)
    {
        if (semaphoreSlim.CurrentCount < 1)
        {
            semaphoreSlim.Release();
        }
    }

    public ValueTask DisposeAsync()
    {
        foreach (var serviceJob in _allServiceJobs.Values)
            UnsubscribeServiceFromConnectedHandler(serviceJob);

        ReleaseSemaphoreIfNeed(_serviceSemaphoreSlim);
        _serviceSemaphoreSlim.Dispose();

        return ValueTask.CompletedTask;
    }

    public async Task<(bool success, Guid parentGuid, Guid serviceGuid)>
      AddSourceItemService(string name,
       IService service,
        int aggregateSourceId,
         IImportSettingsProvider importSettingsProvider,
          IImportSettings importSettings,
           CancellationToken cancellationToken = default)
    {
        await _serviceSemaphoreSlim.WaitAsync(cancellationToken);
        try
        {
            if (_coreServiceJobs.FirstOrDefault(s => s.Value.SourceId == aggregateSourceId && s.Value.IsAggregate
                     && s.Value is ISourceItemListenerJob<IImportServiceJob>).Value
                                is ISourceItemListenerJob<IService> shopCategoryListenerJob)
            {
                var serviceJob = CreateImportServiceJob(service, aggregateSourceId, importSettingsProvider, importSettings);// name, shopImportSettings, shopModel);

                var newServiceJob = shopCategoryListenerJob.AddSource(service);

                _allServiceJobs.TryAdd(newServiceJob.Id, newServiceJob);

                try
                {
                    await EnqueueChildJobAsync((shopCategoryListenerJob as IImportServiceJob)!, newServiceJob, cancellationToken);
                }
                catch
                {
                    _allServiceJobs.TryRemove(newServiceJob.Id, out var _);
                    throw;
                }

                return (true, (shopCategoryListenerJob as IImportServiceJob).Id, newServiceJob.Id);
            }
            else
                throw new Exception($"Aggregate job for source id={aggregateSourceId} not found");

        }
        finally
        {
            ReleaseSemaphoreIfNeed(_serviceSemaphoreSlim);
        }
    }
}