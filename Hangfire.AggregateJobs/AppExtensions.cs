using Hangfire.AggregateJobs.ChildJobStorages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Data.Common;
using System.Net.Sockets;

namespace Hangfire.AggregateJobs;

public static class AppExtensions
{
    public static void ClearChildJobStorage(this IHost host)
    {
        using var scope = host.Services.CreateScope();
        var childJobDbContext = scope.ServiceProvider.GetRequiredService<AggregateJobDbContext>();

        try
        {
            childJobDbContext.Database.EnsureDeleted();
        }
        catch (DbException ex) when (ex.SqlState == "3D000") { }

        childJobDbContext.Database.EnsureCreated();
    }

    public static void UseChildJobOrchestrator<T>(this IHost host, AggregateServerSettings aggregateServerSettings)
    {
        var recurringJobManager = host.Services.GetRequiredService<IRecurringJobManager>();

        recurringJobManager.AddOrUpdate<ChildJobOrchestrator<T>>(ChildJobOrchestrator.Task,
            x => x.Dispatch(aggregateServerSettings.ChildJobCountPerParent,
                            aggregateServerSettings.ChildServerName,
                            aggregateServerSettings.ChildProcessingQueue),
            Cron.Minutely());

        //todo
        using var scope = host.Services.CreateScope();
        var childJobDbContext = scope.ServiceProvider.GetRequiredService<AggregateJobDbContext>();
        var logger = host.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(AppExtensions).FullName!);

        const int maxRetries = 6;
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                childJobDbContext.Database.EnsureCreated();
                return;
            }
            catch (Exception ex) when (attempt < maxRetries && IsTransientConnectionFailure(ex))
            {
                var delay = TimeSpan.FromSeconds(Math.Min(1 << attempt, 30));
                logger.LogWarning(ex,
                    "Transient connection failure while initializing child job storage. Retry {Retry}/{MaxRetries} in {Delay}.",
                    attempt + 1,
                    maxRetries,
                    delay);
                System.Threading.Thread.Sleep(delay);
            }
        }
    }

    private static bool IsTransientConnectionFailure(Exception exception)
    {
        while (true)
        {
            if (exception is SocketException or DbException { IsTransient: true })
                return true;

            if (exception.InnerException is not { } innerException)
                return false;

            exception = innerException;
        }
    }

    public static void UseIddleJobCleanUp(this IHost host)
    {
        var recurringJobManager = host.Services.GetRequiredService<IRecurringJobManager>();
        recurringJobManager.AddOrUpdate<IdleJobChecker>(IdleJobChecker.Task, x => x.Dispatch(null), Cron.Minutely());
    }

    public static void UseExpiredJobCleanUp(this IHost host)
    {
        var recurringJobManager = host.Services.GetRequiredService<IRecurringJobManager>();
        recurringJobManager.AddOrUpdate<IExpiredJobCleanUpManager>(ExpiredJobCleanUpManager.Task, x => x.Dispatch(null, null), Cron.MinuteInterval(10));
    }
}