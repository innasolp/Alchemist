using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Db.Infrastructure.EF.Events;

public class PublishEventSaveChangesInterceptor(IReadOnlyList<SupportedEventType> supportedTypes, IEntityEventPublisher eventPublisher) : SaveChangesInterceptor
{
    private readonly IReadOnlyList<SupportedEventType> _supportedTypes = supportedTypes;

    private readonly IEntityEventPublisher _eventPublisher = eventPublisher;

    private record TrackedChange(object Entity, EntityState State);

    private readonly ConditionalWeakTable<DbContext, List<TrackedChange>> _changes = [];

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        CaptureChanges(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        CaptureChanges(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        var savedChangesResult = await base.SavedChangesAsync(eventData, result, cancellationToken);
        await ProcessSavedChangesAsync(eventData.Context, cancellationToken);
        return savedChangesResult;
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        if (eventData.Context is not null)
            _changes.Remove(eventData.Context);

        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
            _changes.Remove(eventData.Context);

        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void CaptureChanges(DbContext? context)
    {
        if (context is null) return;

        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => new TrackedChange(e.Entity, e.State))
            .ToList();

        _changes.AddOrUpdate(context, entries);
    }

    private async Task ProcessSavedChangesAsync(DbContext? context, CancellationToken cancellationToken)
    {
        if (context is null || !_changes.TryGetValue(context, out var entries))
            return;

        _changes.Remove(context);

        var handledEntries = entries.Where(e=>e.State == EntityState.Added || e.State == EntityState.Modified).
         Join(_supportedTypes, 
                    e=> (e.State, e.Entity.GetType().Name), 
                    st=>((EntityState)st.EntityState, st.EntityType), 
                (e, st)=>new { e.Entity, Event = st.EventName }).ToList();

        foreach(var entry in handledEntries)
        {
            await _eventPublisher.Publish<object, Event<object>>(new Event<object>(entry.Entity, entry.Event, DateTime.Now), cancellationToken);
        }
    }
}