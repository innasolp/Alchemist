using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Db.Infrastructure.EF.Outbox;

public static class DIExtensions
{
    public static IServiceCollection AddOutboxProcessor<TDbContext>(this IServiceCollection services, TimeSpan? pollingInterval = null)
        where TDbContext : DbContext
    {
        services.AddScoped<IOutboxEventPublisher, OutboxEntityEventPublisher>();
        return services.AddHostedService(sp => new OutboxBackgroundService<TDbContext>(
            sp.GetRequiredService<ILogger<OutboxBackgroundService<TDbContext>>>(),
            sp.GetRequiredService<IServiceScopeFactory>(),
            pollingInterval));
    }
}