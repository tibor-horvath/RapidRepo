# Contributing to RapidRepo

Thanks for your interest in RapidRepo. Bug reports, documentation fixes and pull requests are all welcome.

## Before you start

- **Bugs:** [open an issue](https://github.com/tibor-horvath/RapidRepo/issues/new/choose) with a minimal reproduction: the entity, the call and what you expected.
- **Features and behaviour changes:** open an issue first so the design can be agreed before you write code. RapidRepo's behaviour is a contract that every provider must follow, so changes to it need more thought than the code alone suggests.
- **Security issues:** don't open a public issue; see [SECURITY.md](SECURITY.md).

## Building and testing

You need the .NET 11 SDK. The libraries target .NET 10 and .NET 11.

```bash
dotnet build RapidRepo.sln
dotnet test RapidRepo.sln
```

## Repository layout

The shipped packages are under `src/`, and the tests under `tests/`. `RapidRepo.sln` and `Directory.Build.props` stay at the root.

| Project | Purpose |
|---|---|
| `src/RapidRepo` | Provider-neutral contracts and base classes. Must stay free of dependencies |
| `src/RapidRepo.Analyzers` | Roslyn analyzers, packed into the `RapidRepo` package |
| `src/RapidRepo.Analyzers.CodeFixes` | Code fixes for those analyzers, packed next to them |
| `src/RapidRepo.EntityFrameworkCore` | The EF Core provider |
| `src/RapidRepo.Extensions.DependencyInjection` | `AddRapidRepo` and assembly scanning |
| `src/RapidRepo.SourceGenerators` | The `[GenerateUnitOfWork]` source generator |
| `tests/RapidRepo.Testing.Conformance` | Provider-neutral xUnit tests that define the contract (not published) |
| `tests/*.Tests` | Tests for each project; `tests/RapidRepo.EntityFrameworkCore.Tests/Conformance` runs the conformance suite against EF Core |

## Guidelines for changes

- **Behaviour belongs in the conformance suite.** If a change affects write, soft-delete, audit, concurrency, transaction or query behaviour, add or update a test in `tests/RapidRepo.Testing.Conformance` so every provider is held to it, not only EF Core.
- **Keep the contracts provider-neutral.** No EF Core (or other store) types in the `RapidRepo` package.
- **Update the docs.** Public API and behaviour changes need a matching change under [`docs/`](docs/README.md), and XML doc comments on public members.
- **Breaking changes** need a note in the [migration guide](docs/migration/) and a `!` in the PR title (see below).

## Pull requests

PR titles must follow [Conventional Commits](https://www.conventionalcommits.org/), because they become the squash-merge commit and drive [release-please](https://github.com/googleapis/release-please) versioning and the [changelog](CHANGELOG.md). A CI check enforces this. Examples:

```
feat(uow): add explicit transaction support to IUnitOfWork
fix(ef): keep soft-delete filter on derived entities
docs(readme): add an at-a-glance example
feat(repo)!: rename GetAllPagedAsync pageIndex to page
```

Keep PRs focused on one change, and make sure `dotnet test` passes before you request a review.

CI checks the rules above so the PR template doesn't have to:

| Check | Fails when |
|---|---|
| PR title | The title is not a Conventional Commit. |
| Public API | The PR breaks the public API of a shipped package compared with the base branch, and the title has no `!`. Prefer a non-breaking change: add an overload, or mark the old member `[Obsolete]`. |
| Migration note | The title has `!`, but nothing under `docs/migration/` changed. |
| Build | A public or protected member of a shipped package has no XML doc comment (CS1591). Use `/// <inheritdoc />` on members that implement or override a documented one. |

CodeRabbit reviews the parts a check can't decide, such as whether a behaviour change needs a conformance test or a docs update.

## Code of conduct

This project follows its [Code of Conduct](CODE_OF_CONDUCT.md). By taking part, you agree to follow it.

## License

By contributing, you agree that your contributions are licensed under the project's [MIT License](LICENSE).
