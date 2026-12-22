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

The EF Core tests run the conformance suite on EF Core InMemory and SQLite. It also runs on SQL Server and PostgreSQL, in Docker containers that [Testcontainers](https://dotnet.testcontainers.org/) starts, but only when you opt in. Without that, those tests are skipped. To run them, start Docker and set `RAPIDREPO_DATABASE_TESTS` to `all`, or to `sqlserver` or `postgresql`:

```powershell
$env:RAPIDREPO_DATABASE_TESTS = "all"
dotnet test tests/RapidRepo.EntityFrameworkCore.Tests --filter "Category=Database"
```

The first run pulls the images. CI runs these tests in the Database Tests workflow, on pull requests that touch the core, the EF Core provider or the conformance suite, and nightly on `master`. The Build workflow leaves them out.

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

## Dependency updates

Dependabot updates are titled `fix(deps): …`, so each one gets a Release Please PR. Patch and minor updates merge automatically, and the daily Release run then opens or updates that PR. Nothing is released until a maintainer merges it.

The packages under `src/` float within a major (`10.0.*`, `11.0.*`), so a release always packs the latest patches. Dependabot has nothing to bump there, so two references use exact versions to signal a new patch: `Microsoft.EntityFrameworkCore.Sqlite` in the sample and `Microsoft.Extensions.DependencyInjection` in the DI tests. Keep those two exact and the other EF Core and DI references floating: an exact version in the EF Core tests fails to restore (NU1605) as soon as a newer patch ships.

Both signals follow the net11.0 versions. A patch that ships only for EF Core 10 or the .NET 10 DI package opens no Dependabot PR. To release one, merge a `fix(deps): …` PR by hand; the packages pick up the patch when they are packed.

## Release branches

`master` always carries the newest major version. When a stable `(N+1).0.0` release is published, the [Create maintenance release branch](.github/workflows/create-major-release-branch.yml) workflow creates `release-N.x` from the latest stable `N.y.z` tag. Release Please runs on `master` and on every `release-N.x` branch, each with its own `.release-please-manifest.json`, so a maintenance fix ships as an `N.y.z` release without the unreleased changes on `master`. A major gets its branch only after `master` has moved past it, so the two lines never propose the same version.

- **Fix on `master` first**, then cherry-pick the fix into each `release-N.x` branch that needs it, in a PR into that branch. This way no fix is missing from the next major.
- **No breaking changes on a release branch.** One would make Release Please propose `(N+1).0.0`, which clashes with `master`. CI rejects a PR into `release-N.x` when its title, its description or any of its commits marks a breaking change (`!` or a `BREAKING CHANGE:` footer), and the API compatibility check runs there too.
- **Dependency updates are manual.** Dependabot and the weekly security scan only cover `master`, so backport security updates to supported release branches yourself.
- **Older majors:** to maintain a major superseded before the workflow existed, run it by hand (*Actions → Create maintenance release branch → Run workflow*) with the major number, such as `9`. It refuses the major `master` still releases. When the tag predates `release-*` support, the new branch starts with one `ci:` commit that replaces its `.github/workflows` with `master`'s, so CI and Release Please run there.

Maintainer setup that workflows can't do:

- Protect `release-*.x` with the same ruleset and required checks as `master`. If the ruleset requires a pull request, add the account behind `GH_TOKEN` to its bypass list, otherwise the ruleset may block a new branch that starts with the workflow-sync commit.
- After the first maintenance release, check that GitHub still marks the newest major as **Latest**. If it moved to the older line, fix it with `gh release edit <newest tag> --latest`.

## Code of conduct

This project follows its [Code of Conduct](CODE_OF_CONDUCT.md). By taking part, you agree to follow it.

## License

By contributing, you agree that your contributions are licensed under the project's [MIT License](LICENSE).
