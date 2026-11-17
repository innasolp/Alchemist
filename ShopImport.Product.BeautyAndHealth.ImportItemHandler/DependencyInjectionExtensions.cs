using BackgroundTaskQueue;
using Import.Catalog.Product.Factory.Interfaces;
using Message.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace ShopImport.Product.BeautyAndHealth.ImportItemHandler;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddImportProductMessageSender(this IServiceCollection services, Func<IServiceCollection, object, IServiceCollection> action)
    {
        return action(services, ServiceKeys.ImportProductMessageSenderKey);
    }

    public static IServiceCollection AddProductQueueItemHandlerFactory(this IServiceCollection services, object messageSenderKey, string methodName)
    {
        return services.AddSingleton<IProductItemHandlerFactory>((serviceProvider) =>
        {
            var messageSender = serviceProvider.GetRequiredKeyedService<IMessageSender>(messageSenderKey);
            var taskQueue = serviceProvider.GetRequiredService<IBackgroundTaskQueue>();
            return new BeautyAndHealthProductItemHandlerFactory(taskQueue, messageSender, methodName);
        });
    }

    public static IServiceCollection AddProductQueueItemHandlerFactory(this IServiceCollection services, string methodName)
    {
        return services.AddProductQueueItemHandlerFactory(ServiceKeys.ImportProductMessageSenderKey, methodName);
    }
}