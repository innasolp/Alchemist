using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Data.Extensions;

public static class ContextExtensions
{
    public static void SetAddedTsColumn<T>(this EntityTypeBuilder<T> entity)
        where T : class, IAddedTsEntity
    {
        entity.Property(e => e.AddedTs).HasColumnName("added_ts");
    }

    public static void SetChangedTsColumns<T>(this EntityTypeBuilder<T> entity)
        where T : class, IAddedTsEntity, IUpdatedTsEntity
    {
        entity.Property(e => e.AddedTs).HasColumnName("added_ts");
        entity.Property(e => e.UpdatedTs).HasColumnName("updated_ts");
    }
}