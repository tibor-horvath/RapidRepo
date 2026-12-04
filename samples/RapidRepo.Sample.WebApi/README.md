# RapidRepo sample: a shop web API

A small ASP.NET Core minimal API that uses RapidRepo the way an application would: an EF Core `DbContext`, a [generated unit of work](../../docs/RapidRepo.SourceGenerators/generate-unit-of-work.md), a custom repository, auditing with the request's user, soft delete, optimistic concurrency and a transaction across several commits.

It uses a named, shared-cache in-memory SQLite database with a separate connection per context and a keeper connection for the app lifetime. It needs no setup and starts with fresh seed data on every run.

## Run it

```powershell
dotnet run --project samples/RapidRepo.Sample.WebApi
```

The API listens on `http://localhost:5180`. [`RapidRepo.Sample.WebApi.http`](RapidRepo.Sample.WebApi.http) has a request for every endpoint, which you can send from Visual Studio, Rider or VS Code's REST Client.

Writes need an `X-User-Id` header with a GUID. It stands in for a signed-in user, and is the user that commits stamp on `CreatedBy`, `ModifiedBy` and `DeletedBy`.

## What to look at

| File | Shows |
|---|---|
| [`Data/ShopUnitOfWork.cs`](Data/ShopUnitOfWork.cs) | `[GenerateUnitOfWork]`: the whole unit of work is a constructor. The generator adds `Categories`, `Products`, `Orders` and `OrderLines`, and the `IShopUnitOfWorkRepositories` interface |
| [`Data/ProductRepository.cs`](Data/ProductRepository.cs) | A custom repository. The generated `Products` property returns it instead of a generic repository |
| [`Data/ShopDbContext.cs`](Data/ShopDbContext.cs) | Concurrency tokens and soft-delete query filters |
| [`Data/Entities.cs`](Data/Entities.cs) | Plain, audited, soft-deletable and versioned entities |
| [`Program.cs`](Program.cs) | `AddRapidRepo`: the EF Core provider, scanning, the unit of work, the current user and strict mode |
| [`Endpoints/ProductEndpoints.cs`](Endpoints/ProductEndpoints.cs) | Paging with a safe sort, `ETag`/`If-Match` updates, soft delete, the trash and restore |
| [`Endpoints/OrderEndpoints.cs`](Endpoints/OrderEndpoints.cs) | `ExecuteInTransactionAsync`: an order and its lines in one transaction, rolled back when a product is out of stock |
| [`Infrastructure/`](Infrastructure) | The current-user provider, and mapping `ConcurrencyException` to a 409 |

To see the generated code, add `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>` to the project file and build. The files appear under `obj/`. In an IDE, they are also under Dependencies > Analyzers > RapidRepo.SourceGenerators.

## Project references instead of packages

The sample references the library projects in this repository, so it always builds against the current code. In your own application, install the packages instead:

```powershell
dotnet add package RapidRepo.EntityFrameworkCore
dotnet add package RapidRepo.SourceGenerators
```

[`RapidRepo.Sample.WebApi.csproj`](RapidRepo.Sample.WebApi.csproj) shows the matching `PackageReference` lines in comments.
