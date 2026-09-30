using Microsoft.Extensions.DependencyInjection;

namespace Db.Infrastructure.Commands;

internal class CommandHandlerFactory(IServiceScopeFactory serviceScopeFactory) : ICommandHandlerFactory
{
    private readonly IServiceScopeFactory _serviceScopeFactory = serviceScopeFactory;

    public ICommandHandler<TCommand>? GetHandler<TCommand>() where TCommand : ICommand
    {
        var scope = _serviceScopeFactory.CreateScope();
        try
        { 
            var handlerType = typeof(ICommandHandler<>).MakeGenericType(typeof(TCommand));

            return scope.ServiceProvider.GetService(handlerType) as ICommandHandler<TCommand>;
        }
        finally
        {
            scope.Dispose();
        }
    }

    public ICommandHandler<TCommand, TResult>? GetHandler<TCommand, TResult>() where TCommand : ICommand
    {
        var scope = _serviceScopeFactory.CreateScope();

        try
        {
            var handlerType = typeof(ICommandHandler<,>).MakeGenericType(typeof(TCommand), typeof(TResult));

            return scope.ServiceProvider.GetService(handlerType) as ICommandHandler<TCommand, TResult>;
        }
        finally
        {
            scope.Dispose();
        }
    }

    public object? GetHandler(Type commandType)
    {
        var scope = _serviceScopeFactory.CreateScope();

        try
        {
            var handlerType = typeof(ICommandHandler<>).MakeGenericType(commandType);

            return scope.ServiceProvider.GetService(handlerType);
        }
        finally
        {
            scope.Dispose();
        }
    }

    public object? GetHandler(Type commandType, Type resultType)
    {
        var scope = _serviceScopeFactory.CreateScope();

        try
        {
            var handlerType = typeof(ICommandHandler<,>).MakeGenericType(commandType, resultType);

            return scope.ServiceProvider.GetService(handlerType);
        }
        finally
        {
            scope.Dispose();
        }
    }
}