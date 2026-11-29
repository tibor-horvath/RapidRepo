using RapidRepo.Entities;
using RapidRepo.Repositories;
using RapidRepo.Repositories.Interfaces;
using System.Linq.Expressions;

namespace RapidRepo.Extensions.DependencyInjection.Tests.TestData;

/// <summary>
/// A repository with no persistence behind it. Registration tests only need types that implement the contracts and
/// can be constructed without a data source, which keeps this suite free of any provider.
/// </summary>
/// <remarks>
/// It implements only what <see cref="ReadOnlyRepositoryBase{TEntity, TKey}"/> leaves abstract, and the writes; every
/// one of them throws.
/// </remarks>
public abstract class StubRepository<TEntity, TKey> : ReadOnlyRepositoryBase<TEntity, TKey>, IRepository<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : notnull
{
    public override bool Any(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public override Task<bool> AnyAsync(Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public override long Count(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public override Task<long> CountAsync(Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public override TValue Max<TValue>(Expression<Func<TEntity, TValue>> selector, Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public override Task<TValue> MaxAsync<TValue>(Expression<Func<TEntity, TValue>> selector, Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public override TValue Min<TValue>(Expression<Func<TEntity, TValue>> selector, Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public override Task<TValue> MinAsync<TValue>(Expression<Func<TEntity, TValue>> selector, Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public override TEntity? GetFirstOrDefault(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public override TResult? GetFirstOrDefault<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) where TResult : default => throw new NotSupportedException();

    public override Task<TEntity?> GetFirstOrDefaultAsync(Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public override Task<TResult?> GetFirstOrDefaultAsync<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null, CancellationToken cancellationToken = default) where TResult : default => throw new NotSupportedException();

    public override TEntity GetFirst(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public override TResult GetFirst<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) => throw new NotSupportedException();

    public override Task<TEntity> GetFirstAsync(Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public override Task<TResult> GetFirstAsync<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public override TEntity? GetSingleOrDefault(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public override TResult? GetSingleOrDefault<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) where TResult : default => throw new NotSupportedException();

    public override Task<TEntity?> GetSingleOrDefaultAsync(Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public override Task<TResult?> GetSingleOrDefaultAsync<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null, CancellationToken cancellationToken = default) where TResult : default => throw new NotSupportedException();

    public override TEntity GetSingle(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public override TResult GetSingle<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) => throw new NotSupportedException();

    public override Task<TEntity> GetSingleAsync(Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public override Task<TResult> GetSingleAsync<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public override IEnumerable<TEntity> GetAll(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public override IEnumerable<TResult> GetAll<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) => throw new NotSupportedException();

    public override Task<IEnumerable<TEntity>> GetAllAsync(Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public override Task<IEnumerable<TResult>> GetAllAsync<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual void Add(TEntity entity) => throw new NotSupportedException();

    public virtual void AddRange(IEnumerable<TEntity> entities) => throw new NotSupportedException();

    public virtual Task AddAsync(TEntity entity, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual void DeleteById(TKey id) => throw new NotSupportedException();

    public virtual Task DeleteByIdAsync(TKey id, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual void Delete(TEntity entity) => throw new NotSupportedException();

    public virtual void DeleteRange(IEnumerable<TEntity> entities) => throw new NotSupportedException();

    public virtual void Restore(TEntity entity) => throw new NotSupportedException();

    public virtual void RestoreRange(IEnumerable<TEntity> entities) => throw new NotSupportedException();

    public virtual void RestoreById(TKey id, bool includeDeleted = true) => throw new NotSupportedException();

    public virtual Task RestoreByIdAsync(TKey id, bool includeDeleted = true, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual void HardDelete(TEntity entity) => throw new NotSupportedException();

    public virtual void HardDeleteRange(IEnumerable<TEntity> entities) => throw new NotSupportedException();

    public virtual void HardDeleteById(TKey id, bool includeDeleted = false) => throw new NotSupportedException();

    public virtual Task HardDeleteByIdAsync(TKey id, bool includeDeleted = false, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual void Update(TEntity entity) => throw new NotSupportedException();

    public virtual void UpdateRange(IEnumerable<TEntity> entities) => throw new NotSupportedException();
}
