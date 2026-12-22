using RapidRepo.Attributes;
using RapidRepo.EntityFrameworkCore;
using RapidRepo.UnitOfWork;

namespace RapidRepo.Sample.Data;

/// <summary>
/// The only unit-of-work code you write. RapidRepo.SourceGenerators reads the attribute and generates, at build time:
/// <list type="bullet">
///   <item><c>IShopUnitOfWorkRepositories</c>, an interface with one property per repository, and</item>
///   <item>the other half of this partial class, implementing those properties.</item>
/// </list>
/// From <see cref="ShopDbContext"/> it generates <c>Categories</c>, <c>Orders</c> and <c>OrderLines</c> as
/// <c>IRepository&lt;TEntity, long&gt;</c>, and <c>Products</c> as the custom <see cref="IProductRepository"/>.
/// To see the generated files, set <c>EmitCompilerGeneratedFiles</c> in the project file, or expand
/// Dependencies &gt; Analyzers &gt; RapidRepo.SourceGenerators in your IDE.
/// </summary>
[GenerateUnitOfWork(typeof(ShopDbContext))]
public partial class ShopUnitOfWork(ShopDbContext db, UnitOfWorkDependencies<Guid> dependencies)
    // AddRapidRepo registers the dependencies: the current-user provider, the clock, and the services custom
    // repositories are resolved from. Their default user key, Guid.Empty, is stamped when no user is known; strict
    // mode (Program.cs) refuses to stamp it.
    : EfUnitOfWork<Guid>(db, dependencies), IShopUnitOfWork;

/// <summary>What the application injects: the unit-of-work contract plus the generated repository properties.</summary>
public interface IShopUnitOfWork : IUnitOfWork<Guid>, IShopUnitOfWorkRepositories;
