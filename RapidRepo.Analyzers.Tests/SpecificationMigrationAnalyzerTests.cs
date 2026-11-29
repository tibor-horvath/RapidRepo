using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace RapidRepo.Analyzers.Tests;

public class SpecificationMigrationAnalyzerTests
{
    private const string Prelude = """
        using System;
        using System.Linq;
        using System.Linq.Expressions;
        using Microsoft.EntityFrameworkCore;
        using RapidRepo.Entities;
        using RapidRepo.EntityFrameworkCore;
        using RapidRepo.Repositories;
        using RapidRepo.Repositories.Interfaces;

        public class Employee : BaseEntity<int>
        {
            public string Name { get; set; } = "";
            public bool IsActive { get; set; }
        }

        public sealed record Dto(string Name);

        public interface IEmployeeRepository : IRepository<Employee, int> { }

        public class EmployeeRepository(DbContext context) : EfRepository<Employee, int>(context), IEmployeeRepository
        {
            // Renames the parameters, which C# allows on an override; the analyzer must still see the contract's.
            public override System.Collections.Generic.IEnumerable<Employee> GetAll(
                Expression<Func<Employee, bool>>? filter = null,
                SortOrder<Employee>? sort = null,
                ReadOptions? readOptions = null) => [];

            public override System.Collections.Generic.IEnumerable<TResult> GetAll<TResult>(
                Expression<Func<Employee, TResult>> projection,
                Expression<Func<Employee, bool>>? filter = null,
                SortOrder<Employee>? sort = null,
                ReadOptions? readOptions = null) => [];

            // Not part of the contract, so never flagged however it looks.
            public void Sort(Expression<Func<Employee, bool>>? condition = null, SortOrder<Employee>? orderBy = null) { }
        }

        """;

    internal static readonly IReadOnlyList<MetadataReference> References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .Concat(
            [
                MetadataReference.CreateFromFile(typeof(RapidRepo.Entities.BaseEntity<int>).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(RapidRepo.EntityFrameworkCore.EfRepository<,>).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Microsoft.EntityFrameworkCore.DbContext).Assembly.Location),
            ])
            .GroupBy(r => Path.GetFileName(r.Display))
            .Select(g => g.First())
            .ToList();

    private static async Task<ImmutableArray<Diagnostic>> Analyze(string body)
    {
        var source = Prelude + $$"""
            public class Caller
            {
                public void Run(IEmployeeRepository repo, IReadOnlyRepository<Employee, int> readOnly, EmployeeRepository concrete)
                {
                    var byName = SortOrder<Employee>.By(e => e.Name);
                    {{body}}
                }
            }
            """;

        var compilation = CSharpCompilation.Create(
            "Sample",
            [CSharpSyntaxTree.ParseText(source)],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                .WithNullableContextOptions(NullableContextOptions.Enable));

        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        errors.Should().BeEmpty("the sample must compile");

        var diagnostics = await compilation
            .WithAnalyzers([new SpecificationMigrationAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return diagnostics;
    }

    [Theory]
    [InlineData("repo.GetAll(e => e.IsActive);")]
    [InlineData("repo.GetAll();")]
    [InlineData("repo.GetAll(e => e.IsActive, null);")]
    [InlineData("repo.GetAll(e => e.IsActive, orderBy: default);")]
    [InlineData("repo.Count(e => e.IsActive);")]
    [InlineData("repo.GetFirstOrDefault(e => e.IsActive);")]
    [InlineData("repo.GetAllPaged(e => e.IsActive, pageIndex: 2);")]
    [InlineData("repo.GetAll(e => new Dto(e.Name));")]
    [InlineData("repo.GetAllPaged(e => new Dto(e.Name), pageSize: 5);")]
    [InlineData("repo.GetById(1, e => e.Name);")]
    [InlineData("repo.GetByIds(new[] { 1 }, e => e.Name);")]
    [InlineData("repo.GetAll(Specification<Employee>.Where(e => e.IsActive).OrderBy(e => e.Name));")]
    [InlineData("repo.GetAll(Specification<Employee>.Where(e => e.IsActive).Select(e => new Dto(e.Name)));")]
    [InlineData("repo.GetAll(spec => spec.Where(e => e.IsActive).OrderBy(e => e.Name));")]
    [InlineData("repo.GetAll(spec => spec.Where(e => e.IsActive).Select(e => new Dto(e.Name)));")]
    [InlineData("readOnly.GetAllPaged(spec => spec.OrderBy(byName), pageIndex: 2);")]
    [InlineData("concrete.GetAll(spec => spec.OrderByDescending(e => e.Name).Select(e => new Dto(e.Name)));")]
    [InlineData("concrete.Sort(e => e.IsActive, byName);")]
    [InlineData("concrete.GetAll(e => e.IsActive);")]
    [InlineData("concrete.GetAll(e => new Dto(e.Name));")]
    [InlineData("Enumerable.Empty<Employee>().AsQueryable().OrderBy(e => e.Name);")]
    public async Task CallsThatStayValidIn10_DoNotWarn(string call)
    {
        (await Analyze(call)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("repo.GetAll(orderBy: byName);", "GetAll", "an orderBy")]
    [InlineData("repo.GetAll(e => e.IsActive, byName);", "GetAll", "an orderBy")]
    [InlineData("readOnly.GetFirst(orderBy: SortOrder<Employee>.By(e => e.Name));", "GetFirst", "an orderBy")]
    [InlineData("repo.GetAllPaged(orderBy: byName, pageIndex: 2);", "GetAllPaged", "an orderBy")]
    [InlineData("_ = repo.GetAllAsync(orderBy: byName);", "GetAllAsync", "an orderBy")]
    [InlineData("repo.GetAll(e => new Dto(e.Name), e => e.IsActive);", "GetAll", "a selector and a condition")]
    [InlineData("repo.GetSingle(e => new Dto(e.Name), condition: e => e.IsActive);", "GetSingle", "a selector and a condition")]
    [InlineData("_ = repo.GetAllPagedAsync(e => new Dto(e.Name), e => e.IsActive);", "GetAllPagedAsync", "a selector and a condition")]
    [InlineData("concrete.GetAll(sort: byName);", "GetAll", "an orderBy")]
    [InlineData("concrete.GetAll(e => e.IsActive, byName);", "GetAll", "an orderBy")]
    [InlineData("concrete.GetAll(e => new Dto(e.Name), e => e.IsActive);", "GetAll", "a selector and a condition")]
    [InlineData("concrete.GetAll(projection: e => new Dto(e.Name), filter: e => e.IsActive);", "GetAll", "a selector and a condition")]
    [InlineData("concrete.GetFirstOrDefault(orderBy: byName);", "GetFirstOrDefault", "an orderBy")]
    public async Task CallsThat10Removes_Warn(string call, string method, string reason)
    {
        var diagnostic = (await Analyze(call)).Should().ContainSingle().Subject;

        diagnostic.Id.Should().Be("RRMIG002");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostic.GetMessage().Should().Contain($"'{method}' with {reason}").And.Contain("Specification<Employee>");
        diagnostic.Location.SourceTree!.ToString()
            .Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length)
            .Should().Be(method, "the diagnostic points at the method name");
    }

    [Fact]
    public async Task ACompilationWithoutRapidRepo_IsIgnored()
    {
        var compilation = CSharpCompilation.Create(
            "Plain",
            [CSharpSyntaxTree.ParseText("class C { void M() { System.Console.WriteLine(); } }")],
            References.Where(r => !Path.GetFileName(r.Display!).StartsWith("RapidRepo", StringComparison.Ordinal)));

        (await compilation.WithAnalyzers([new SpecificationMigrationAnalyzer()]).GetAnalyzerDiagnosticsAsync())
            .Should().BeEmpty();
    }

    [Fact]
    public void TheRule_LinksToTheMigrationGuide()
    {
        SpecificationMigrationAnalyzer.Rule.HelpLinkUri.Should().EndWith("docs/migration/9.x-to-10.0.md");
    }
}
