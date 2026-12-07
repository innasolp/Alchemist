using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Db.Infrastructure.EF.Events;

public static class DbContextOptionsBuilderExtensions
{
    public static void AddSaveChangesEventRaising(this DbContextOptionsBuilder optionsBuilder, IServiceProvider serviceProvider,
        IReadOnlyList<SupportedEventType> supportedTypes)
    {
        var entityEventPublisher = serviceProvider.GetRequiredService<IEntityEventPublisher>();

        optionsBuilder.AddInterceptors(new PublishEventSaveChangesInterceptor(supportedTypes, entityEventPublisher));
    }
}