namespace Db.Infrastructure.EF.Outbox;

internal enum OutboxMessageState
{
    Created,
    Processing,
    Confirmed,
    Failed
}