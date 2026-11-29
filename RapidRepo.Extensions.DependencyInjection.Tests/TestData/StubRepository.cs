using RapidRepo.Dtos;
using RapidRepo.Entities;
using RapidRepo.Repositories;
using RapidRepo.Repositories.Interfaces;
using System.Linq.Expressions;

namespace RapidRepo.Extensions.DependencyInjection.Tests.TestData;

/// <summary>
/// A repository with no persistence behind it. Registration tests only need types that implement the contracts and
/// can be constructed without a data source, which keeps this suite free of any provider.
/// </summary>
/// <remarks>Generated from the <see cref="IRepository{TEntity, TKey}"/> declarations; every member throws.</remarks>
public abstract class StubRepository<TEntity, TKey> : IRepository<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : notnull
{
    public virtual bool ExistsById(TKey id, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Task<bool> ExistsByIdAsync(TKey id, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual TEntity? GetById(TKey id, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult? GetById<TResult>(TKey id, Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Task<TEntity?> GetByIdAsync(TKey id, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult?> GetByIdAsync<TResult>( TKey id, Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual IEnumerable<TEntity> GetByIds(IEnumerable<TKey> ids, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual IEnumerable<TResult> GetByIds<TResult>( IEnumerable<TKey> ids, Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Task<IEnumerable<TEntity>> GetByIdsAsync( IEnumerable<TKey> ids, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<IEnumerable<TResult>> GetByIdsAsync<TResult>( IEnumerable<TKey> ids, Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual bool Any(Expression<Func<TEntity, bool>> condition, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual bool Any(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual bool Any(Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Task<bool> AnyAsync( Expression<Func<TEntity, bool>> condition, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<bool> AnyAsync( Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<bool> AnyAsync( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual int Count(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual int Count(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual int Count(Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Task<int> CountAsync( Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<int> CountAsync( Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<int> CountAsync( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual TEntity? GetFirstOrDefault(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult? GetFirstOrDefault<TResult>(Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null) where TResult : class => throw new NotSupportedException();

    public virtual TEntity? GetFirstOrDefault(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult? GetFirstOrDefault<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TEntity? GetFirstOrDefault( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult? GetFirstOrDefault<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Task<TEntity?> GetFirstOrDefaultAsync( Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult?> GetFirstOrDefaultAsync<TResult>( Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null, CancellationToken cancellationToken = default) where TResult : class => throw new NotSupportedException();

    public virtual Task<TEntity?> GetFirstOrDefaultAsync( Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult?> GetFirstOrDefaultAsync<TResult>( Specification<TEntity, TResult> specification, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TEntity?> GetFirstOrDefaultAsync( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult?> GetFirstOrDefaultAsync<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual TEntity GetFirst(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult GetFirst<TResult>(Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null) where TResult : class => throw new NotSupportedException();

    public virtual TEntity GetFirst(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult GetFirst<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TEntity GetFirst(Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult GetFirst<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Task<TEntity> GetFirstAsync( Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult> GetFirstAsync<TResult>( Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null, CancellationToken cancellationToken = default) where TResult : class => throw new NotSupportedException();

    public virtual Task<TEntity> GetFirstAsync( Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult> GetFirstAsync<TResult>( Specification<TEntity, TResult> specification, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TEntity> GetFirstAsync( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult> GetFirstAsync<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual TEntity? GetSingleOrDefault(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult? GetSingleOrDefault<TResult>(Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null) where TResult : class => throw new NotSupportedException();

    public virtual TEntity? GetSingleOrDefault(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult? GetSingleOrDefault<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TEntity? GetSingleOrDefault( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult? GetSingleOrDefault<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Task<TEntity?> GetSingleOrDefaultAsync( Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult?> GetSingleOrDefaultAsync<TResult>( Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null, CancellationToken cancellationToken = default) where TResult : class => throw new NotSupportedException();

    public virtual Task<TEntity?> GetSingleOrDefaultAsync( Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult?> GetSingleOrDefaultAsync<TResult>( Specification<TEntity, TResult> specification, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TEntity?> GetSingleOrDefaultAsync( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult?> GetSingleOrDefaultAsync<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual TEntity GetSingle(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult GetSingle<TResult>(Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null) where TResult : class => throw new NotSupportedException();

    public virtual TEntity GetSingle(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult GetSingle<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TEntity GetSingle(Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual TResult GetSingle<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Task<TEntity> GetSingleAsync( Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult> GetSingleAsync<TResult>( Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null, CancellationToken cancellationToken = default) where TResult : class => throw new NotSupportedException();

    public virtual Task<TEntity> GetSingleAsync( Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult> GetSingleAsync<TResult>( Specification<TEntity, TResult> specification, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TEntity> GetSingleAsync( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<TResult> GetSingleAsync<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual IEnumerable<TEntity> GetAll(Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual IEnumerable<TResult> GetAll<TResult>(Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null) where TResult : class => throw new NotSupportedException();

    public virtual IEnumerable<TEntity> GetAll(Specification<TEntity>? specification = null, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual IEnumerable<TResult> GetAll<TResult>(Specification<TEntity, TResult> specification, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual IEnumerable<TEntity> GetAll( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual IEnumerable<TResult> GetAll<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Task<IEnumerable<TEntity>> GetAllAsync( Expression<Func<TEntity, bool>>? condition, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<IEnumerable<TResult>> GetAllAsync<TResult>( Expression<Func<TEntity, TResult>> selector, ReadOptions? options = null, CancellationToken cancellationToken = default) where TResult : class => throw new NotSupportedException();

    public virtual Task<IEnumerable<TEntity>> GetAllAsync( Specification<TEntity>? specification = null, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<IEnumerable<TResult>> GetAllAsync<TResult>( Specification<TEntity, TResult> specification, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<IEnumerable<TEntity>> GetAllAsync( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<IEnumerable<TResult>> GetAllAsync<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Paged<TEntity> GetAllPaged( Expression<Func<TEntity, bool>>? condition, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Paged<TResult> GetAllPaged<TResult>( Expression<Func<TEntity, TResult>> selector, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null) where TResult : class => throw new NotSupportedException();

    public virtual Paged<TEntity> GetAllPaged( Specification<TEntity>? specification = null, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Paged<TResult> GetAllPaged<TResult>( Specification<TEntity, TResult> specification, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Paged<TEntity> GetAllPaged( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Paged<TResult> GetAllPaged<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null) => throw new NotSupportedException();

    public virtual Task<Paged<TEntity>> GetAllPagedAsync( Expression<Func<TEntity, bool>>? condition, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<Paged<TResult>> GetAllPagedAsync<TResult>( Expression<Func<TEntity, TResult>> selector, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null, CancellationToken cancellationToken = default) where TResult : class => throw new NotSupportedException();

    public virtual Task<Paged<TEntity>> GetAllPagedAsync( Specification<TEntity>? specification = null, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<Paged<TResult>> GetAllPagedAsync<TResult>( Specification<TEntity, TResult> specification, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<Paged<TEntity>> GetAllPagedAsync( Func<SpecificationBuilder<TEntity>, Specification<TEntity>> build, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public virtual Task<Paged<TResult>> GetAllPagedAsync<TResult>( Func<SpecificationBuilder<TEntity>, Specification<TEntity, TResult>> build, int pageIndex = 1, int pageSize = 10, ReadOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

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
