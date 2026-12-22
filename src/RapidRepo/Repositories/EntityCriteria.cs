using RapidRepo.Entities;
using System.Linq.Expressions;

namespace RapidRepo.Repositories;

/// <summary>
/// The criteria of id reads and writes, built in one place so that every repository, read side and write side,
/// translates them the same way.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <typeparam name="TKey">The type of the entity's identifier.</typeparam>
public static class EntityCriteria<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : notnull
{
    /// <summary>
    /// The criterion of an id read: the entity with identifier <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The identifier.</param>
    /// <returns>The criterion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="id"/> is null.</exception>
    public static Expression<Func<TEntity, bool>> ById(TKey id)
    {
        ArgumentNullException.ThrowIfNull(id);

        return e => id.Equals(e.Id);
    }

    /// <summary>
    /// The criterion of a multi-id read: the entities whose identifier is in <paramref name="ids"/>. A collection,
    /// so that providers can translate it to <c>IN</c>.
    /// </summary>
    /// <param name="ids">The identifiers.</param>
    /// <returns>The criterion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ids"/> is null.</exception>
    public static Expression<Func<TEntity, bool>> ByIds(ICollection<TKey> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);

        return e => ids.Contains(e.Id);
    }
}
