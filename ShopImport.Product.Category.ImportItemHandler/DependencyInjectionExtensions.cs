using BackgroundTaskQueue;
using Message.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Import.Factory.Interfaces;
using Import.Catalog.Category.Interfaces;

namespace ShopImport.Product.Category.ImportItemHandler;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddImportCategoryMessageSender(this IServiceCollection services, Func<IServiceCollection, object, IServiceCollection> action)
    {
        return action(services, ServiceKeys.ImportCategoryMessageSenderKey);
    }

    public static IServiceCollection AddCategoryQueueItemHandler(this IServiceCollection services, object messageSenderKey, string methodName)
    {
        return services.AddSingleton<IFactory<ICategoryItemHandler<Import.Catalog.Category.Interfaces.Category>>>((serviceProvider) =>
        {
            var messageSender = serviceProvider.GetRequiredKeyedService<IMessageSender>(messageSenderKey);
            var taskQueue = serviceProvider.GetRequiredService<IBackgroundTaskQueue>();
            return new CategoryQueueItemHandlerFactory(taskQueue, messageSender, methodName);
        });
    }
}