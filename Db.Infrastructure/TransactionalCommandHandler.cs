namespace Db.Infrastructure;

public abstract class TransactionalCommandHandler<TCommand>(IUnitOfWork unitOfWork)
    : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    protected IUnitOfWork UnitOfWork { get; } = unitOfWork;

    public async Task Handle(TCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            await UnitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            await HandleCommand(command, cancellationToken).ConfigureAwait(false);

            await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            await UnitOfWork.CommitTransactionAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            await UnitOfWork.RollbackTransactionAsync(cancellationToken).ConfigureAwait(false);

            throw;
        }
    }

    protected abstract Task HandleCommand(TCommand command, CancellationToken cancellationToken);    
}

public abstract class TransactionalCommandHandler<TCommand, TResult>(IUnitOfWork unitOfWork)
    : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand
{
    protected IUnitOfWork UnitOfWork { get; } = unitOfWork;

    public async Task<TResult> Handle(TCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            await UnitOfWork.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            var result = await HandleCommand(command, cancellationToken).ConfigureAwait(false);

            await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            await UnitOfWork.CommitTransactionAsync(cancellationToken).ConfigureAwait(false);

            return result;
        }
        catch
        {
            await UnitOfWork.RollbackTransactionAsync(cancellationToken).ConfigureAwait(false);

            throw;
        }
    }

    protected abstract Task<TResult> HandleCommand(TCommand command, CancellationToken cancellationToken);
}