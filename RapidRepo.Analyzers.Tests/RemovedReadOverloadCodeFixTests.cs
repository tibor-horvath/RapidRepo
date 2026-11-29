using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using RapidRepo.Analyzers.CodeFixes;
using static RapidRepo.Analyzers.Tests.CodeFixHarness;

namespace RapidRepo.Analyzers.Tests;

/// <summary>
/// RRMIG002 in 10.0: calls to the removed 9.x read overloads are reported, and the code fix rewrites them as
/// specification reads that compile.
/// </summary>
public class RemovedReadOverloadCodeFixTests
{
    private const string Prelude = """
        using System;
        using System.Linq;
        using System.Linq.Expressions;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.EntityFrameworkCore;
        using RapidRepo.Entities;
        using RapidRepo.EntityFrameworkCore;
        using RapidRepo.Repositories;
        using RapidRepo.Repositories.Interfaces;

        public class Product : BaseEntity<int>
        {
            public string Name { get; set; } = "";
            public bool IsActive { get; set; }
            public DateTime CreatedAt { get; set; }
        }

        public sealed record Dto(string Name);

        public interface IShopUnitOfWork
        {
            IRepository<Product, int> Products { get; }
        }

        public class ProductRepository(DbContext context) : EfRepository<Product, int>(context);

        """;

    private static string Sample(string body) => Prelude + $$"""
        public class Caller
        {
            public async Task Run(
                IReadOnlyRepository<Product, int> repo,
                IReadOnlyRepository<Product, int>? maybe,
                IShopUnitOfWork uow,
                ProductRepository concrete,
                SortOrder<Product> order,
                ReadOptions opts,
                CancellationToken ct,
                Expression<Func<Product, bool>> c,
                Expression<Func<Product, Dto>> s)
            {
                {{body}}
            }

            private static Expression<Func<Product, string>> MakeSelector() => p => p.Name;

            private static Expression<Func<Product, bool>> MakeCondition() => p => p.IsActive;
        }
        """;

    public static TheoryData<string, string> BuilderRewrites => new()
    {
        { "repo.GetAll(orderBy: SortOrder<Product>.By(p => p.Name));", "repo.GetAll(spec => spec.OrderBy(p => p.Name));" },
        { "repo.GetAll(p => p.IsActive, SortOrder<Product>.By(p => p.Name));", "repo.GetAll(spec => spec.Where(p => p.IsActive).OrderBy(p => p.Name));" },
        {
            "repo.GetFirst(p => p.IsActive, SortOrder<Product>.ByDescending(p => p.CreatedAt).ThenBy(p => p.Id));",
            "repo.GetFirst(spec => spec.Where(p => p.IsActive).OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id));"
        },
        { "repo.GetAll(p => new Dto(p.Name), p => p.IsActive);", "repo.GetAll(spec => spec.Where(p => p.IsActive).Select(p => new Dto(p.Name)));" },
        { "repo.GetAllPaged(p => p.IsActive, order, pageIndex: 2, pageSize: 25);", "repo.GetAllPaged(spec => spec.Where(p => p.IsActive).OrderBy(order), pageIndex: 2, pageSize: 25);" },
        {
            "await repo.GetAllPagedAsync(selector: s, condition: c, orderBy: order, pageIndex: 1, pageSize: 25, options: opts, cancellationToken: ct);",
            "await repo.GetAllPagedAsync(spec => spec.Where(c).OrderBy(order).Select(s), pageIndex: 1, pageSize: 25, options: opts, cancellationToken: ct);"
        },
        { "repo.GetAllPaged(p => p.IsActive, null, 2, 25);", "repo.GetAllPaged(spec => spec.Where(p => p.IsActive), 2, 25);" },
        { "await repo.GetAllAsync(c, order, opts, ct);", "await repo.GetAllAsync(spec => spec.Where(c).OrderBy(order), opts, ct);" },
        { "await repo.GetFirstOrDefaultAsync(c, order, cancellationToken: ct);", "await repo.GetFirstOrDefaultAsync(spec => spec.Where(c).OrderBy(order), cancellationToken: ct);" },
        { "repo.GetAll<Dto>(p => new Dto(p.Name), p => p.IsActive);", "repo.GetAll(spec => spec.Where(p => p.IsActive).Select(p => new Dto(p.Name)));" },
        { "repo.GetSingleOrDefault(p => p.Name, p => p.Id == 1);", "repo.GetSingleOrDefault(spec => spec.Where(p => p.Id == 1).Select(p => p.Name));" },
        { "await repo.GetSingleAsync(s, c, opts, ct);", "await repo.GetSingleAsync(spec => spec.Where(c).Select(s), opts, ct);" },
        { "repo.GetAll(p => p.Name, null, order);", "repo.GetAll(spec => spec.OrderBy(order).Select(p => p.Name));" },
        { "repo.GetAll(default, order, opts);", "repo.GetAll(spec => spec.OrderBy(order), opts);" },
        { "uow.Products.GetAll(p => p.IsActive, order);", "uow.Products.GetAll(spec => spec.Where(p => p.IsActive).OrderBy(order));" },
        { "maybe?.GetAll(p => p.IsActive, order);", "maybe?.GetAll(spec => spec.Where(p => p.IsActive).OrderBy(order));" },
        { "concrete.GetAll(p => p.IsActive, order);", "concrete.GetAll(spec => spec.Where(p => p.IsActive).OrderBy(order));" },
    };

    [Theory]
    [MemberData(nameof(BuilderRewrites))]
    public async Task TheBuilderAction_RewritesTheCall_AndTheResultCompiles(string before, string after)
    {
        var fixedSource = await FixAsync(Sample(before), SpecificationRewriteCodeFixProvider.BuilderKey);

        fixedSource.Should().Contain(after);
    }

    public static TheoryData<string, string> ExplicitRewrites => new()
    {
        {
            "repo.GetFirst(p => p.IsActive, SortOrder<Product>.ByDescending(p => p.CreatedAt).ThenBy(p => p.Id));",
            "repo.GetFirst(Specification<Product>.Where(p => p.IsActive).OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id));"
        },
        { "repo.GetAll(orderBy: order);", "repo.GetAll(new Specification<Product>().OrderBy(order));" },
        { "repo.GetAll(p => new Dto(p.Name), p => p.IsActive);", "repo.GetAll(Specification<Product>.Where(p => p.IsActive).Select(p => new Dto(p.Name)));" },
    };

    [Theory]
    [MemberData(nameof(ExplicitRewrites))]
    public async Task TheExplicitAction_NamesTheEntityType(string before, string after)
    {
        var fixedSource = await FixAsync(Sample(before), SpecificationRewriteCodeFixProvider.ExplicitKey);

        fixedSource.Should().Contain(after);
    }

    [Fact]
    public async Task BothActions_AreOffered_BuilderFirst()
    {
        var (document, diagnostic) = await SingleDiagnosticAsync(Sample("repo.GetAll(p => p.IsActive, order);"));

        var actions = await ActionsAsync(document, diagnostic);

        actions.Select(a => a.Title).Should().Equal("Rewrite as specification", "Rewrite as specification (explicit type)");
    }

    [Fact]
    public async Task TheDiagnostic_IsAnError_OnTheMethodName_AndSaysWhy()
    {
        var (_, diagnostic) = await SingleDiagnosticAsync(Sample("repo.GetAllPaged(p => p.IsActive, order, 2, 25);"));

        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.GetMessage().Should().Be(
            "'GetAllPaged' with an orderBy was removed in RapidRepo 10.0. Pass a Specification<Product> instead.");
        diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan).Should().Be("GetAllPaged");
    }

    [Theory]
    [InlineData("repo.GetAll(p => p.IsActive);")]
    [InlineData("repo.GetAll(spec => spec.OrderBy(p => p.Name));")]
    [InlineData("repo.GetAll(42);")]
    [InlineData("repo.Count(order);")]
    [InlineData("repo.GetAll(\"name\", order);")]
    public async Task CallsThatBind_OrMatchNoRemovedOverload_AreNotReported(string call)
    {
        var diagnostics = await DiagnosticsAsync(Documents(Sample(call))[0].Project);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task BuildQuery_IsRewrittenWithAnExplicitType_Only()
    {
        var source = Prelude + """
            public class ActiveProducts(DbContext context) : EfRepository<Product, int>(context)
            {
                public IQueryable<Product> Active() => BuildQuery(p => p.IsActive, SortOrder<Product>.By(p => p.Name), null);

                public IQueryable<Product> Named() => BuildQuery(p => p.Name != "");
            }
            """;

        var documents = Documents(source);
        var diagnostics = await DiagnosticsAsync(documents[0].Project);
        diagnostics.Should().HaveCount(2);

        var actions = await ActionsAsync(documents[0], diagnostics[0]);
        actions.Select(a => a.Title).Should().Equal("Rewrite as specification");

        var solution = await FixAllAsync(documents[0], FixAllScope.Document, SpecificationRewriteCodeFixProvider.ExplicitKey);
        (await ErrorsAsync(solution.GetProject(documents[0].Project.Id)!)).Should().BeEmpty();
        var fixedSource = (await solution.GetDocument(documents[0].Id)!.GetTextAsync()).ToString();
        fixedSource.Should().Contain("BuildQuery(Specification<Product>.Where(p => p.IsActive).OrderBy(p => p.Name), null)");
        fixedSource.Should().Contain("BuildQuery(Specification<Product>.Where(p => p.Name != \"\"))");
    }

    [Fact]
    public async Task TheExplicitAction_AddsTheUsing_WhenItIsMissing()
    {
        var source = """
            using RapidRepo.Entities;
            using RapidRepo.Repositories.Interfaces;

            public class Product : BaseEntity<int>
            {
                public bool IsActive { get; set; }
            }

            public class Caller
            {
                public void Run(IReadOnlyRepository<Product, int> repo, RapidRepo.Repositories.SortOrder<Product> order) =>
                    repo.GetAll(p => p.IsActive, order);
            }
            """;

        var fixedSource = await FixAsync(source, SpecificationRewriteCodeFixProvider.ExplicitKey);

        fixedSource.Should().Contain("using RapidRepo.Repositories;");
        fixedSource.Should().Contain("repo.GetAll(Specification<Product>.Where(p => p.IsActive).OrderBy(order));");
    }

    [Fact]
    public async Task TheExplicitAction_RespectsAGlobalUsing()
    {
        var source = """
            using RapidRepo.Entities;
            using RapidRepo.Repositories.Interfaces;

            public class Product : BaseEntity<int>
            {
                public bool IsActive { get; set; }
            }

            public class Caller
            {
                public void Run(IReadOnlyRepository<Product, int> repo, SortOrder<Product> order) =>
                    repo.GetAll(p => p.IsActive, order);
            }
            """;

        var documents = Documents(source, "global using RapidRepo.Repositories;");
        var fixedSource = await FixAsync(documents[0], SpecificationRewriteCodeFixProvider.ExplicitKey);

        fixedSource.Should().NotContain("using RapidRepo.Repositories;");
        fixedSource.Should().Contain("repo.GetAll(Specification<Product>.Where(p => p.IsActive).OrderBy(order));");
    }

    [Fact]
    public async Task ArgumentsWithSideEffects_MoveIntoLocals_InTheirOriginalOrder()
    {
        var fixedSource = await FixAsync(
            Sample("var names = repo.GetAll(MakeSelector(), MakeCondition());"),
            SpecificationRewriteCodeFixProvider.BuilderKey);

        fixedSource.Should().Contain("""
                    var selector = MakeSelector();
                    var condition = MakeCondition();
                    var names = repo.GetAll(spec => spec.Where(condition).Select(selector));
            """);
    }

    [Fact]
    public async Task ArgumentsWithSideEffects_GetNoFix_WithoutAStatementToPrecede()
    {
        var source = Prelude + """
            public class Caller(IReadOnlyRepository<Product, int> repo)
            {
                public int Count => repo.GetAll(MakeSelector(), MakeCondition()).Count();

                private static Expression<Func<Product, string>> MakeSelector() => p => p.Name;

                private static Expression<Func<Product, bool>> MakeCondition() => p => p.IsActive;
            }
            """;

        var (document, diagnostic) = await SingleDiagnosticAsync(source);

        (await ActionsAsync(document, diagnostic)).Should().BeEmpty();
    }

    [Fact]
    public async Task TheBuilderParameter_AvoidsNamesInScope()
    {
        var fixedSource = await FixAsync(
            Sample("var spec = 1; repo.GetAll(orderBy: order);"),
            SpecificationRewriteCodeFixProvider.BuilderKey);

        fixedSource.Should().Contain("repo.GetAll(s1 => s1.OrderBy(order));", "spec is a local here, and s a parameter of Run");
    }

    [Fact]
    public async Task AMultiLineCall_PutsEachStepOnItsOwnLine()
    {
        var fixedSource = await FixAsync(
            Sample("""
                var page = await repo.GetAllPagedAsync(
                            selector: s,
                            condition: c,
                            orderBy: order,
                            pageIndex: 1,
                            pageSize: 25,
                            cancellationToken: ct);
                """),
            SpecificationRewriteCodeFixProvider.BuilderKey);

        fixedSource.Should().Contain("""
            var page = await repo.GetAllPagedAsync(
                        spec => spec
                            .Where(c)
                            .OrderBy(order)
                            .Select(s),
                        pageIndex: 1,
                        pageSize: 25,
                        cancellationToken: ct);
            """);
    }

    [Fact]
    public async Task FixAll_RewritesEveryCallInTheSolution()
    {
        var documents = Documents(
            Sample("repo.GetAll(p => p.IsActive, order); repo.GetFirst(c, order);"),
            """
            using RapidRepo.Repositories;
            using RapidRepo.Repositories.Interfaces;

            public class Other
            {
                public void Run(IReadOnlyRepository<Product, int> repo, SortOrder<Product> order) => repo.GetAll(orderBy: order);
            }
            """);

        var solution = await FixAllAsync(documents[0], FixAllScope.Solution);
        var project = solution.GetProject(documents[0].Project.Id)!;

        (await ErrorsAsync(project)).Should().BeEmpty();
        (await DiagnosticsAsync(project)).Should().BeEmpty();
        (await project.GetDocument(documents[0].Id)!.GetTextAsync()).ToString()
            .Should().Contain("repo.GetAll(spec => spec.Where(p => p.IsActive).OrderBy(order)); repo.GetFirst(spec => spec.Where(c).OrderBy(order));");
        (await project.GetDocument(documents[1].Id)!.GetTextAsync()).ToString()
            .Should().Contain("repo.GetAll(spec => spec.OrderBy(order))");
    }

    private static Task<string> FixAsync(string source, string equivalenceKey) => FixAsync(Documents(source)[0], equivalenceKey);

    /// <summary>Applies the action with <paramref name="equivalenceKey"/>, and checks the fixed project compiles.</summary>
    private static async Task<string> FixAsync(Document document, string equivalenceKey)
    {
        var diagnostics = await DiagnosticsAsync(document.Project);
        diagnostics.Should().ContainSingle();

        var action = (await ActionsAsync(document, diagnostics[0])).Single(a => a.EquivalenceKey == equivalenceKey);
        var solution = await ApplyAsync(action);
        var project = solution.GetProject(document.Project.Id)!;

        (await ErrorsAsync(project)).Should().BeEmpty("the fixed code must compile");

        return (await project.GetDocument(document.Id)!.GetTextAsync()).ToString();
    }

    private static async Task<(Document Document, Diagnostic Diagnostic)> SingleDiagnosticAsync(string source)
    {
        var document = Documents(source)[0];
        var diagnostics = await DiagnosticsAsync(document.Project);

        return (document, diagnostics.Should().ContainSingle().Subject);
    }
}
