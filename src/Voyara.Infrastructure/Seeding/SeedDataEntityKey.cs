using Microsoft.EntityFrameworkCore;
using Voyara.SharedKernel.Entities;

namespace Voyara.Infrastructure.Seeding;

internal static class SeedDataEntityKey
{
    public static void SetGuidId<TEntity>(DbContext dbContext, TEntity entity, Guid id)
        where TEntity : BaseEntity
    {
        if (id == Guid.Empty)
        {
            throw new InvalidDataException($"A non-empty identifier is required for {typeof(TEntity).Name} seed data.");
        }

        dbContext.Entry(entity).Property<Guid>("Id").CurrentValue = id;
    }

    public static void EnsureUnique<TRecord, TKey>(
        IReadOnlyCollection<TRecord> records,
        Func<TRecord, TKey> keySelector,
        string fileName)
        where TKey : notnull
    {
        var duplicate = records.GroupBy(keySelector).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidDataException(
                $"Development seed file '{fileName}' contains duplicate key '{duplicate.Key}'.");
        }
    }
}
