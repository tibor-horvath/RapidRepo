using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using RapidRepo.Analyzers.CodeFixes;
using System.Collections.Immutable;

namespace RapidRepo.Analyzers.Tests;

/// <summary>
/// RRMIG003: <c>EfReadOptions&lt;TEntity&gt;.Include</c> is suggested to become the provider-neutral
/// <c>ReadOptions&lt;TEntity&gt;.Includes</c>, and the fix rewrites a plain include chain. RRMIG004:
/// <c>new EfReadOptions&lt;TEntity&gt;</c> that sets nothing EF Core specific is suggested to become
/// <c>new ReadOptions&lt;TEntity&gt;</c>.
/// </summary>
public class ReadOptionsCodeFixTests
{
    private const string Model = """
        namespace Shop
        {
            using System.Collections.Generic;

            public class Household : RapidRepo.Entities.BaseEntity<long> { }
            public class Product : RapidRepo.Entities.BaseEntity<long> { }

            public class Vehicle : RapidRepo.Entities.BaseEntity<long>
            {
                public Household Household { get; set; } = null!;
            }

            public class Line : RapidRepo.Entities.BaseEntity<long>
            {
                public int Quantity { get; set; }
                public Product Product { get; set; } = null!;
            }

            public class FuelEntry : RapidRepo.Entities.BaseEntity<long>
            {
                public Vehicle Vehicle { get; set; } = null!;
                public List<Line> Lines { get; set; } = [];
            }
        }
        """;

    private static readonly CodeFixProvider Provider = new ReadOptionsCodeFixProvider();

    [Fact]
    public async Task ReferenceChain_IsRewritten_AndTheUsingAdded()
    {
        const string source = """
            using Microsoft.EntityFrameworkCore;
            using RapidRepo.EntityFrameworkCore;

            namespace Shop;

            public static class Reads
            {
                public static EfReadOptions<FuelEntry> Options() => new()
                {
                    Include = q => q.Include(f => f.Vehicle).ThenInclude(v => v.Household),
                    Track = false,
                };
            }
            """;

        var fixedText = await FixAsync(source);

        fixedText.Should().Contain("Includes = Includes<FuelEntry>.Of(f => f.Vehicle).ThenInclude(v => v.Household),");
        fixedText.Should().Contain("using RapidRepo.Repositories;");
        fixedText.Should().Contain("Track = false,");
    }

    [Fact]
    public async Task CollectionChain_WithAFilter_AndSeveralPaths_IsRewritten()
    {
        const string source = """
            using Microsoft.EntityFrameworkCore;
            using RapidRepo.EntityFrameworkCore;
            using RapidRepo.Repositories;
            using System.Linq;

            namespace Shop;

            public static class Reads
            {
                public static EfReadOptions<FuelEntry> Options() => new()
                {
                    Include = q => q
                        .Include(f => f.Lines.Where(l => l.Quantity > 0)).ThenInclude(l => l.Product)
                        .Include(f => f.Vehicle),
                };
            }
            """;

        var fixedText = await FixAsync(source);

        fixedText.Should().Contain("Includes = Includes<FuelEntry>");
        fixedText.Should().Contain(".Of(f => f.Lines.Where(l => l.Quantity > 0)).ThenInclude(l => l.Product)");
        fixedText.Should().Contain(".Include(f => f.Vehicle),");
        fixedText.Split("using RapidRepo.Repositories;").Should().HaveCount(2, "the using exists already");
    }

    [Theory]
    [InlineData("q => q.Include(\"Vehicle\")")]
    [InlineData("q => q.Include(f => f.Vehicle).AsSplitQuery()")]
    [InlineData("q => q.Where(f => f.Id > 0).Include(f => f.Vehicle)")]
    [InlineData("Shared")]
    public async Task OtherIncludes_AreReported_WithoutAFix(string include)
    {
        var source = $$"""
            using System;
            using System.Linq;
            using Microsoft.EntityFrameworkCore;
            using Microsoft.EntityFrameworkCore.Query;
            using RapidRepo.EntityFrameworkCore;

            namespace Shop;

            public static class Reads
            {
                private static readonly Func<IQueryable<FuelEntry>, IIncludableQueryable<FuelEntry, object>> Shared =
                    q => q.Include(f => f.Vehicle);

                public static EfReadOptions<FuelEntry> Options() => new() { Include = {{include}} };
            }
            """;

        var document = CodeFixHarness.Documents(Model, source)[1];
        var diagnostic = (await DiagnosticsAsync(document.Project)).Should().ContainSingle().Which;

        (await ActionsAsync(document, diagnostic)).Should().BeEmpty();
    }

    [Fact]
    public async Task ConsumerIncludeExtension_IsReported_WithoutAFix()
    {
        // The consumer's own Include binds before EF Core's and filters too; Includes would silently drop that.
        const string source = """
            using System;
            using System.Linq;
            using System.Linq.Expressions;
            using Microsoft.EntityFrameworkCore;
            using Microsoft.EntityFrameworkCore.Query;
            using RapidRepo.EntityFrameworkCore;

            namespace Shop;

            public static class FilteredIncludes
            {
                public static IIncludableQueryable<FuelEntry, Vehicle> Include(
                    this IQueryable<FuelEntry> query, Expression<Func<FuelEntry, Vehicle>> navigation) =>
                    EntityFrameworkQueryableExtensions.Include(query.Where(f => f.Id > 0), navigation);
            }

            public static class Reads
            {
                public static EfReadOptions<FuelEntry> Options() => new() { Include = q => q.Include(f => f.Vehicle) };
            }
            """;

        var document = CodeFixHarness.Documents(Model, source)[1];
        var diagnostic = (await DiagnosticsAsync(document.Project)).Should().ContainSingle().Which;

        (await ActionsAsync(document, diagnostic)).Should().BeEmpty();
    }

    [Fact]
    public async Task Diagnostic_IsInformational_AndOnlyForEfReadOptionsInclude()
    {
        const string source = """
            using Microsoft.EntityFrameworkCore;
            using RapidRepo.EntityFrameworkCore;
            using RapidRepo.Repositories;

            namespace Shop;

            public class Other { public object? Include { get; init; } }

            public static class Reads
            {
                public static object[] Options() =>
                [
                    new EfReadOptions<Vehicle> { Include = q => q.Include(v => v.Household) },
                    new ReadOptions<Vehicle> { Includes = Includes<Vehicle>.Of(v => v.Household) },
                    new EfReadOptions<Vehicle> { Includes = Includes<Vehicle>.Of(v => v.Household), Track = false },
                    new Other { Include = 1 },
                ];
            }
            """;

        var document = CodeFixHarness.Documents(Model, source)[1];
        var diagnostic = (await DiagnosticsAsync(document.Project)).Should().ContainSingle().Which;

        diagnostic.Id.Should().Be("RRMIG003");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Info, "Include keeps working, so no build may fail on it");
        diagnostic.GetMessage().Should().Be(
            "'EfReadOptions<Vehicle>.Include' needs EF Core. 'Includes' on ReadOptions<Vehicle> loads the same data with any provider.");
    }

    private const string Reads = """
        using Microsoft.EntityFrameworkCore;
        using RapidRepo.EntityFrameworkCore;
        using RapidRepo.Repositories.Interfaces;

        namespace Shop;

        public static class Reads
        {
            public static object Read(IReadOnlyRepository<Vehicle, long> repo) =>
                repo.GetAll(options: OPTIONS);
        }
        """;

    [Fact]
    public async Task IncludeFix_AlsoSwitchesTheType_WhenNothingEfSpecificIsLeft()
    {
        var fixedText = await FixAsync(Reads.Replace("OPTIONS",
            "new EfReadOptions<Vehicle> { Include = q => q.Include(v => v.Household), Track = false }"));

        fixedText.Should().Contain("repo.GetAll(options: new ReadOptions<Vehicle> { Includes = Includes<Vehicle>.Of(v => v.Household), Track = false });");
        fixedText.Should().Contain("using RapidRepo.Repositories;");
    }

    [Fact]
    public async Task IncludeFix_KeepsEfReadOptions_WhenAnEfSpecificMemberIsSet()
    {
        var fixedText = await FixAsync(Reads.Replace("OPTIONS",
            "new EfReadOptions<Vehicle> { Include = q => q.Include(v => v.Household), SplitQuery = true }"));

        fixedText.Should().Contain("new EfReadOptions<Vehicle> { Includes = Includes<Vehicle>.Of(v => v.Household), SplitQuery = true }");
    }

    [Theory]
    [InlineData("new EfReadOptions<Vehicle> { Track = false }", "new ReadOptions<Vehicle> { Track = false }")]
    [InlineData("new EfReadOptions<Vehicle> { IncludeDeleted = true, Includes = Includes<Vehicle>.Of(v => v.Household) }",
        "new ReadOptions<Vehicle> { IncludeDeleted = true, Includes = Includes<Vehicle>.Of(v => v.Household) }")]
    [InlineData("new EfReadOptions<Vehicle>()", "new ReadOptions<Vehicle>()")]
    public async Task NeutralEfReadOptions_BecomeReadOptions(string options, string expected)
    {
        var source = "using RapidRepo.Repositories;\n" + Reads.Replace("OPTIONS", options);

        var fixedText = await FixAsync(source, "RRMIG004");

        fixedText.Should().Contain($"repo.GetAll(options: {expected});");
    }

    [Theory]
    [InlineData("new EfReadOptions<Vehicle> { Track = false, SplitQuery = true }")]
    [InlineData("new EfReadOptions<Vehicle> { IgnoreAllQueryFilters = true }")]
    [InlineData("Shared")]
    public async Task EfReadOptions_WithEfMembers_OrNotCreatedInPlace_AreNotReported(string options)
    {
        var source = Reads.Replace("OPTIONS", options).Replace(
            "public static object Read(",
            "private static readonly EfReadOptions<Vehicle> Shared = new EfReadOptions<Vehicle> { Track = false };\n\n    public static object Read(");

        var document = CodeFixHarness.Documents(Model, source)[1];

        (await DiagnosticsAsync(document.Project)).Should().BeEmpty();
    }

    [Fact]
    public async Task EfReadOptions_KeptAsEfReadOptions_AreNotReported()
    {
        const string source = """
            using RapidRepo.EntityFrameworkCore;

            namespace Shop;

            public static class Reads
            {
                public static object Read(IEfReadOnlyRepository<Vehicle, long> repo)
                {
                    var options = new EfReadOptions<Vehicle> { Track = false };
                    return (repo.Query(new EfReadOptions<Vehicle> { Track = false }), repo.GetAll(options: options));
                }
            }
            """;

        var document = CodeFixHarness.Documents(Model, source)[1];

        (await DiagnosticsAsync(document.Project)).Should().BeEmpty(
            "a variable or Query(EfReadOptions<T>) needs the EF type, so changing it would break code elsewhere");
    }

    [Fact]
    public async Task FixAll_RewritesEveryDiagnosticInADocument_InOnePass()
    {
        // Each fix adds the same using; the batch fixer took those for conflicts and kept only one fix per document.
        const string source = """
            using Microsoft.EntityFrameworkCore;
            using RapidRepo.EntityFrameworkCore;
            using RapidRepo.Repositories.Interfaces;

            namespace Shop;

            public static class Reads
            {
                public static object[] Read(IReadOnlyRepository<Vehicle, long> repo) =>
                [
                    repo.GetAll(options: new EfReadOptions<Vehicle> { Track = false }),
                    repo.GetAll(options: new EfReadOptions<Vehicle> { IncludeDeleted = true }),
                    repo.GetAll(options: new EfReadOptions<Vehicle> { Include = q => q.Include(v => v.Household), Track = false }),
                    repo.GetAll(options: new EfReadOptions<Vehicle> { Include = q => q.Include(v => v.Household), SplitQuery = true }),
                ];
            }
            """;

        var document = CodeFixHarness.Documents(Model, source)[1];
        var diagnostics = await DiagnosticsAsync(document.Project);
        diagnostics.Select(d => d.Id).Should().Equal("RRMIG004", "RRMIG004", "RRMIG003", "RRMIG003");

        var context = new FixAllContext(
            document,
            Provider,
            FixAllScope.Document,
            ReadOptionsCodeFixProvider.ReadOptionsEquivalence,
            ["RRMIG003", "RRMIG004"],
            new FixedDiagnostics(diagnostics),
            CancellationToken.None);

        var action = await Provider.GetFixAllProvider()!.GetFixAsync(context);
        var solution = await CodeFixHarness.ApplyAsync(action!);
        var fixedDocument = solution.GetDocument(document.Id)!;

        (await CodeFixHarness.ErrorsAsync(fixedDocument.Project)).Should().BeEmpty();
        (await DiagnosticsAsync(fixedDocument.Project)).Should().BeEmpty("every diagnostic is fixed in the one pass");

        var fixedText = (await fixedDocument.GetTextAsync()).ToString();
        fixedText.Should().Contain("new ReadOptions<Vehicle> { Track = false }");
        fixedText.Should().Contain("new ReadOptions<Vehicle> { IncludeDeleted = true }");
        fixedText.Should().Contain("new ReadOptions<Vehicle> { Includes = Includes<Vehicle>.Of(v => v.Household), Track = false }");
        fixedText.Should().Contain("new EfReadOptions<Vehicle> { Includes = Includes<Vehicle>.Of(v => v.Household), SplitQuery = true }");
        fixedText.Split(["using RapidRepo.Repositories;"], StringSplitOptions.None).Should().HaveCount(2, "the using is added once");
    }

    private sealed class FixedDiagnostics(ImmutableArray<Diagnostic> diagnostics) : FixAllContext.DiagnosticProvider
    {
        public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);

        public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);

        public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>([]);
    }

    private static async Task<string> FixAsync(string source, string id = "RRMIG003")
    {
        var document = CodeFixHarness.Documents(Model, source)[1];
        var diagnostic = (await DiagnosticsAsync(document.Project)).Should().ContainSingle().Which;
        diagnostic.Id.Should().Be(id);

        var action = (await ActionsAsync(document, diagnostic)).Should().ContainSingle().Which;
        var solution = await CodeFixHarness.ApplyAsync(action);
        var fixedDocument = solution.GetDocument(document.Id)!;

        (await CodeFixHarness.ErrorsAsync(fixedDocument.Project)).Should().BeEmpty();
        (await DiagnosticsAsync(fixedDocument.Project)).Should().BeEmpty("nothing is left to rewrite");

        return (await fixedDocument.GetTextAsync()).ToString();
    }

    private static async Task<ImmutableArray<Diagnostic>> DiagnosticsAsync(Project project)
    {
        var compilation = await project.GetCompilationAsync();
        var diagnostics = await compilation!
            .WithAnalyzers([new EfIncludeAnalyzer(), new NeutralReadOptionsAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();
        return [.. diagnostics.OrderBy(d => d.Location.SourceSpan.Start)];
    }

    private static async Task<IReadOnlyList<CodeAction>> ActionsAsync(Document document, Diagnostic diagnostic)
    {
        var actions = new List<CodeAction>();
        await Provider.RegisterCodeFixesAsync(new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action), CancellationToken.None));
        return actions;
    }
}
