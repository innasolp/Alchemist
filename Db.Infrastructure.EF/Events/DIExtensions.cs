using Microsoft.Extensions.DependencyInjection;

namespace Db.Infrastructure.EF.Events;

public static class DIExtensions
{
    public static IServiceCollection AddEntitySavedEventPublisher(this IServiceCollection services, object? eventHandlerKey = null)        
    {
        return eventHandlerKey != null 
         ? services.AddScoped<IEntityEventPublisher, EntityEventPublisher>(sp => new EntityEventPublisher(sp, eventHandlerKey))
         : services.AddScoped<IEntityEventPublisher, EntityEventPublisher>();
    }

    public static IServiceCollection AddKeyedEntitySavedEventPublisher(this IServiceCollection services, object key, object? eventHandlerKey = null)        
    {
        return eventHandlerKey != null 
         ? services.AddKeyedScoped<IEntityEventPublisher, EntityEventPublisher>(key, (sp, key) => new EntityEventPublisher(sp, eventHandlerKey))
         : services.AddKeyedScoped<IEntityEventPublisher, EntityEventPublisher>(key);
    }
}