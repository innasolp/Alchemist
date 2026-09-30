using Db.Infrastructure.Commands;
using Microsoft.EntityFrameworkCore;

namespace Db.Infrastructure.EF;

public class CreateCommandHandler<T, TCreateCommand>(IUnitOfWork unitOfWork, DbContext dbContext)
    : TransactionalCommandHandler<TCreateCommand, T>(unitOfWork)
    where TCreateCommand : CreateCommand<T>
    where T:class
{
    protected override async Task<T> HandleCommand(TCreateCommand command, CancellationToken cancellationToken)
    {
        var tracking = await dbContext.Set<T>().AddAsync(command.Entity, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return tracking.Entity;
    }
}

public class CreateCommandHandler<T>(IUnitOfWork unitOfWork, DbContext dbContext)
    : CreateCommandHandler<T, CreateCommand<T>>(unitOfWork,dbContext)
    where T : class
{
}