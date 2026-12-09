using Autofac;
using BackgroundTaskQueue;
using Message.Interfaces;

namespace Db.Infrastructure.Messages;

public static class DIExtensions
{
    public static void AddBackgroundMessageHandlers(this ContainerBuilder containerBuilder)
    {
        containerBuilder.RegisterGeneric(typeof(BackgroundMessageHandler<,>)).As(typeof(IEventHandler<,>));
    }

    public static void AddKeyedBackgroundMessageHandlers(this ContainerBuilder containerBuilder, object  key,
     object? messageSenderKey = null, object? taskQueueKey = null)
    {
        containerBuilder.RegisterGeneric((context, types)=> {
            var closedType = typeof(BackgroundMessageHandler<,>).MakeGenericType(types);
            var messageSender = messageSenderKey is null  
                    ? context.Resolve<IMessageSender>()
                    : context.ResolveKeyed<IMessageSender>(messageSenderKey);
            var taskQueue = taskQueueKey is null 
                ? context.Resolve<IBackgroundTaskQueue>() 
                : context.ResolveKeyed<IBackgroundTaskQueue>(taskQueueKey);
            return Activator.CreateInstance(closedType, messageSender, taskQueue)!;
        })
        .Keyed(key, typeof(IEventHandler<,>));
    }

    public static void AddBackgroundMessageHandler<T,TEvent>(this ContainerBuilder containerBuilder)
        where TEvent:class, IEvent<T>
    {
        containerBuilder.RegisterType(typeof(BackgroundMessageHandler<T, TEvent>)).As(typeof(IEventHandler<T, TEvent>));
    }

    public static void AddCallbackBackgroundMessageHandlers(this ContainerBuilder containerBuilder)
    {
        containerBuilder.RegisterGeneric(typeof(CallbackBackgroundMessageHandler<,>)).As(typeof(IEventHandler<,>)).SingleInstance();
    }

    public static void AddKeyedCallbackBackgroundMessageHandlers(this ContainerBuilder containerBuilder, object  key,
     object? ackMessageSenderKey = null, object? taskQueueKey = null)
    {
        containerBuilder.RegisterGeneric((context, types)=> {
            var closedType = typeof(CallbackBackgroundMessageHandler<,>).MakeGenericType(types);
            var ackMessageSender = ackMessageSenderKey is null  
                    ? context.Resolve<IAcknowlegefulMessageSender>()
                    : context.ResolveKeyed<IAcknowlegefulMessageSender>(ackMessageSenderKey);
            var taskQueue = taskQueueKey is null 
                ? context.Resolve<IBackgroundTaskQueue>() 
                : context.ResolveKeyed<IBackgroundTaskQueue>(taskQueueKey);
            return Activator.CreateInstance(closedType, ackMessageSender, taskQueue)!;
        })
        .Keyed( key, typeof(IEventHandler<,>));
    }
}