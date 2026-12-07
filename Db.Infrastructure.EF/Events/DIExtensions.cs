using Microsoft.Extensions.DependencyInjection;

namespace Db.Infrastructure.EF.Events;

public static class DIExtensions
{
    public static IServiceCollection AddEntitySavedEventPublisher(this IServiceCollection services)        
    {
        return services.AddScoped<IEntityEventPublisher, EntityEventPublisher>();
    }
}