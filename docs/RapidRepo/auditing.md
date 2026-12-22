# Auditing

At commit, the unit of work stamps who changed each entity and when. The audit fields come from the entity's base class (see [Entities](entities.md)); this page covers how they are filled in, where the user comes from, and the clock. The rules are provider-neutral.

---

## How auditing works

At commit, the unit of work works out what happened to each entity and stamps the audit fields, using one timestamp for the whole commit:

| Change | Fields set |
|---|---|
| Added | `CreatedAt`; `CreatedBy` for `IAuditableEntity<TUserKey>` |
| Added and soft-deleted before the commit | As Added, plus `DeletedAt`; `DeletedBy` for `IDeletableEntity<TUserKey>`. The row is inserted as deleted |
| Modified | `ModifiedAt`; `ModifiedBy` for `IAuditableEntity<TUserKey>` |
| Soft-deleted (not deleted → deleted) | `ModifiedAt` / `ModifiedBy`, plus `DeletedAt`; `DeletedBy` for `IDeletableEntity<TUserKey>` |
| Restored (deleted → not deleted) | `ModifiedAt` / `ModifiedBy`; `DeletedAt` and `DeletedBy` cleared |

- The user is the one passed to `Commit`, else the one from the [current-user provider](#the-current-user), else the unit of work's default user.
- User fields are stamped only on entities whose user key type matches the unit of work's `TUserKey`.
- Only the soft-delete *transition* stamps `DeletedAt` / `DeletedBy`. Editing an entity that is already deleted keeps who deleted it and when. See [Soft Delete](soft-delete.md).

These rules live in the core as `AuditStamper<TUserKey>`, so every provider applies them the same way.

---

## The current user

Pass the current user to a commit to record them in the audit fields:

```csharp
await unitOfWork.CommitAsync(userId: currentUserId);
```

To avoid passing the user to every commit, give the unit of work an `ICurrentUserProvider<TUserKey>` (namespace `RapidRepo.Auditing`). It tells the unit of work who is making the changes, so services can call `CommitAsync()` without threading a user through every method:

```csharp
public interface ICurrentUserProvider<TUserKey> where TUserKey : struct
{
    TUserKey? GetCurrentUserId();   // null when there is none: a background job, an anonymous request
}
```

At commit the audit user is resolved in this order:

```
explicit userId argument  >  ICurrentUserProvider  >  the unit of work's default user key
```

- An explicit `userId` always wins, and the provider is then not asked.
- The provider is asked at most once per commit, so every entity in a commit gets the same user, just as they share one timestamp.
- When the provider returns `null`, the default user key is stamped, for example a system user for jobs and seeding.

### Giving the unit of work a provider

A unit of work gets the provider through the `UnitOfWorkDependencies<TUserKey>` passed to its base constructor. `AddRapidRepo` registers them, so the unit of work takes them as a constructor parameter, as the [source generator](../RapidRepo.SourceGenerators/generate-unit-of-work.md) examples do:

```csharp
[GenerateUnitOfWork(typeof(AppDbContext))]   // generates Products, required by IAppUnitOfWork
public partial class AppUnitOfWork(AppDbContext db, UnitOfWorkDependencies<Guid> dependencies)
    : EfUnitOfWork<Guid>(db, dependencies), IAppUnitOfWork;
```

The dependencies resolve the provider and `RequireCurrentUser` at the first commit, not when the unit of work is created. Register the provider with `UseCurrentUserProvider` or `UseCurrentUser` in `AddRapidRepo`; see [Dependency Injection — Current user](../RapidRepo.Extensions.DependencyInjection/dependency-injection.md#current-user).

To pass a provider yourself, for example without a container, set it on the dependencies:

```csharp
var unitOfWork = new AppUnitOfWork(db, new UnitOfWorkDependencies<Guid> { CurrentUserProvider = currentUser });
```

A property you set replaces the registered service, also on dependencies from the container: `dependencies with { CurrentUserProvider = currentUser }`.

> Before 10.2, a unit of work passed its `IServiceProvider` to the base, or the provider itself: `EfUnitOfWork<Guid>(db, Guid.Empty, sp)`. Those constructors still work but are obsolete, and 11.0 removes them.

### ASP.NET Core example

RapidRepo has no ASP.NET Core dependency, because claim types and user-ID formats vary by application. A provider over `IHttpContextAccessor` takes a few lines:

```csharp
public sealed class HttpContextUserProvider(IHttpContextAccessor accessor) : ICurrentUserProvider<Guid>
{
    public Guid? GetCurrentUserId() =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : null;
}

// Program.cs
builder.Services.AddHttpContextAccessor();
builder.Services.AddRapidRepo(options =>
{
    options.UseEntityFrameworkCore<AppDbContext>();
    options.UseUnitOfWork<AppUnitOfWork>();
    options.UseCurrentUserProvider<HttpContextUserProvider, Guid>();
});
```

Services then commit without a user:

```csharp
public async Task CreateAsync(Product product)
{
    unitOfWork.Products.Add(product);
    await unitOfWork.CommitAsync();   // CreatedBy = the signed-in user
}
```

### Requiring a user

By default a commit with no user stamps the default user key, often `Guid.Empty`, so a forgotten user goes unnoticed. Turn on strict mode to throw instead:

```csharp
options.RequireCurrentUser = true;   // in AddRapidRepo
```

With strict mode on, a commit with neither a `userId` nor a user from the current-user provider throws `InvalidOperationException` as soon as it would stamp a user field, before anything is persisted.

- The user fields are `CreatedBy` and `ModifiedBy` on `IAuditableEntity<TUserKey>`, and `DeletedBy` on `IDeletableEntity<TUserKey>`.
- A commit that stamps none of them still succeeds without a user, for example one that changes only entities without user fields, or only `CreatedAt`/`ModifiedAt` on an `IAuditableEntity`.
- Jobs that legitimately write user fields without a signed-in user pass one explicitly, such as their system user.

Strict mode is read from `CurrentUserOptions` in the unit of work's service provider. A unit of work without a service provider can override `RequireCurrentUser` instead:

```csharp
protected override bool RequireCurrentUser => true;
```

---

## Controlling the clock

Audit times come from the `TimeProvider` of the `UnitOfWorkDependencies<TUserKey>`: the one registered in the container, otherwise `TimeProvider.System`. Register your own to make audit times deterministic, for example in tests:

```csharp
services.AddSingleton<TimeProvider>(fakeClock);
```

Without a container, set it on the dependencies:

```csharp
var unitOfWork = new AppUnitOfWork(db, products, new UnitOfWorkDependencies<Guid> { TimeProvider = fakeClock });
```
