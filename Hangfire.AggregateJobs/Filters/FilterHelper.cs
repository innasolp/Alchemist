using Hangfire.Server;
using Microsoft.Extensions.DependencyInjection;

namespace Hangfire.AggregateJobs.Filters;

internal static class FilterHelper
{
    public static IServiceScope CreateSafeScope(PerformContext performContext)
    {
        var activator = JobActivator.Current
                ?? throw new InvalidOperationException("Hangfire JobActivator is not initialized.");

        var activatorScope = activator.BeginScope(performContext);

        try
        {
            var serviceProvider = activatorScope.Resolve(typeof(IServiceProvider)) as IServiceProvider
                ?? throw new InvalidOperationException("ServiceProvider not found in Hangfire Activator Scope.");

            return serviceProvider.CreateScope();
        }
        finally
        {
            activatorScope.DisposeScope();
        }
    }
}