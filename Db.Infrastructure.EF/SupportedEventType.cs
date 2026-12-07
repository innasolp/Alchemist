namespace Db.Infrastructure.EF;

public record SupportedEventType(string EventName, int EntityState, string EntityType);