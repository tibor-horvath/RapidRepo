# RapidRepo documentation

New to RapidRepo? Start with the [Quick Start](../README.md#quick-start), then read **Entities**, **Repositories** and **Unit of Work** in order.

## Core concepts (`RapidRepo`)

| Page | What it covers |
|---|---|
| [Entities](RapidRepo/entities.md) | Base classes and choosing one |
| [Repositories](RapidRepo/repositories.md) | Repository interfaces, how writes behave, custom methods |
| [Unit of Work](RapidRepo/unit-of-work.md) | Defining and implementing a unit of work, `GetRepository`, committing |
| [Querying](RapidRepo/querying.md) | Filtering, sorting, projection, paging, bulk operations |

## Features

| Page | What it covers |
|---|---|
| [Soft Delete](RapidRepo/soft-delete.md) | `IDeletableEntity`, reading deleted rows, restore, permanent removal |
| [Auditing](RapidRepo/auditing.md) | Audit stamping rules, the current user, strict mode, the clock |
| [Optimistic Concurrency](RapidRepo/concurrency.md) | `IVersionedEntity`, updates from a client, handling conflicts |
| [Transactions](RapidRepo/transactions.md) | Grouping commits, nested calls, retries, opening a transaction by hand |
| [Bulk Operations](RapidRepo/bulk-operations.md) | Set-based update, delete, hard delete and restore that keep the soft-delete, audit, version and tenant rules |
| [Multi-Tenancy](RapidRepo/multi-tenancy.md) | `ITenantEntity`, the current tenant, write guards, overrides and host scopes, validation |

## Recipes

| Page | What it covers |
|---|---|
| [Recipes](RapidRepo/recipes.md) | End-to-end ASP.NET Core examples: a paged admin grid, optional search filters, an infinite-scroll feed, `ETag`/`If-Match` edits, an order in a transaction, a trash bin, a job over every tenant, exception mapping, testing with a fixed clock |
| [Sample web API](../samples/RapidRepo.Sample.WebApi) | A runnable ASP.NET Core app with several of these recipes, a generated unit of work and a custom repository |

## Reference

| Page | What it covers |
|---|---|
| [API Reference](RapidRepo/api-reference.md) | Every read and write method, `ReadOptions`, `SortOrder<T>`, `Paged<T>` |
| [Writing a provider](RapidRepo/providers.md) | What a new provider implements, and the conformance suite |

## Packages

| Package | Page | What it covers |
|---|---|---|
| `RapidRepo.EntityFrameworkCore` | [EF Core](RapidRepo.EntityFrameworkCore/entity-framework-core.md) | `EfRepository`, `EfUnitOfWork`, `EfReadOptions`, custom queries, query filters, concurrency tokens, transactions |
| `RapidRepo.EntityFrameworkCore` | [EF Core registration](RapidRepo.EntityFrameworkCore/ef-core-registration.md) | `UseEntityFrameworkCore`, generic repositories per `DbSet`, multiple contexts |
| `RapidRepo.Extensions.DependencyInjection` | [Dependency Injection](RapidRepo.Extensions.DependencyInjection/dependency-injection.md) | `AddRapidRepo`, scanning, filters, lifetime, the current user, providers |
| `RapidRepo.SourceGenerators` | [Generated Unit of Work](RapidRepo.SourceGenerators/generate-unit-of-work.md) | `[GenerateUnitOfWork]`, attribute reference, diagnostics |
| `RapidRepo.Testing` | [In-memory provider](RapidRepo.Testing/in-memory-provider.md) | `InMemoryStore`, seeding, change tracking, transactions, portable expressions, known differences |

## Upgrading

- [Migrating from 8.x to 9.0](migration/8.x-to-9.0.md)
- [Migrating from 9.x to 10.0](migration/9.x-to-10.0.md) (in progress)
