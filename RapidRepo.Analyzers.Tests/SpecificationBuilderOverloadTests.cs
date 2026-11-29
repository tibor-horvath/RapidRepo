using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace RapidRepo.Analyzers.Tests;

/// <summary>
/// The builder overloads (<c>GetAll(spec =&gt; spec.Where(...))</c>) take one lambda, like the condition and selector
/// overloads. The compiler keeps the overload whose lambda body binds; these tests pin which one that is, on interface
/// and class receivers, and the one case that is ambiguous.
/// </summary>
public class SpecificationBuilderOverloadTests
{
    private const string Prelude = """
        using System;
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

        // An entity with a member the builder also has, returning bool: the one ambiguous case.
        public class Archive : BaseEntity<int>
        {
            public bool All() => true;
        }

        public sealed record Dto(string Name);

        public class EmployeeRepository(DbContext context) : EfRepository<Employee, int>(context);

        """;

    private static (Compilation Compilation, IReadOnlyList<Diagnostic> Errors) Compile(string body)
    {
        var source = Prelude + $$"""
            public class Caller
            {
                public void Run(
                    IReadOnlyRepository<Employee, int> repo,
                    EmployeeRepository concrete,
                    IReadOnlyRepository<Archive, int> archives)
                {
                    {{body}}
                }
            }
            """;

        var compilation = CSharpCompilation.Create(
            "Sample",
            [CSharpSyntaxTree.ParseText(source)],
            SpecificationMigrationAnalyzerTests.References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                .WithNullableContextOptions(NullableContextOptions.Enable));

        return (compilation, compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList());
    }

    /// <summary>The type of the first parameter of the method the sample's only call binds to.</summary>
    private static string FirstParameterOfTheBoundOverload(string call)
    {
        var (compilation, errors) = Compile(call);
        errors.Should().BeEmpty("the sample must compile");

        var tree = compilation.SyntaxTrees.Single();
        var invocation = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.Text == "Run")
            .DescendantNodes().OfType<InvocationExpressionSyntax>().First();
        var method = (IMethodSymbol)compilation.GetSemanticModel(tree).GetSymbolInfo(invocation).Symbol!;

        return method.OriginalDefinition.Parameters[0].Type.ToDisplayString();
    }

    private const string Condition = "System.Linq.Expressions.Expression<System.Func<TEntity, bool>>?";
    private const string Selector = "System.Linq.Expressions.Expression<System.Func<TEntity, TResult>>";
    private const string Builder =
        "System.Func<RapidRepo.Repositories.SpecificationBuilder<TEntity>, RapidRepo.Repositories.Specification<TEntity>>";
    private const string ProjectingBuilder =
        "System.Func<RapidRepo.Repositories.SpecificationBuilder<TEntity>, RapidRepo.Repositories.Specification<TEntity, TResult>>";

    [Theory]
    [InlineData("repo.GetAll(e => e.IsActive);", Condition)]
    [InlineData("concrete.GetAll(e => e.IsActive);", Condition)]
    [InlineData("repo.GetAll(e => new Dto(e.Name));", Selector)]
    [InlineData("concrete.GetAll(e => new Dto(e.Name));", Selector)]
    [InlineData("repo.GetAll(spec => spec.Where(e => e.IsActive));", Builder)]
    [InlineData("concrete.GetAll(spec => spec.Where(e => e.IsActive));", Builder)]
    [InlineData("repo.GetAllPaged(spec => spec.OrderBy(e => e.Name), pageIndex: 2);", Builder)]
    [InlineData("repo.GetAll(spec => spec.Where(e => e.IsActive).Select(e => new Dto(e.Name)));", ProjectingBuilder)]
    [InlineData("concrete.GetAll(spec => spec.All().Select(e => new { e.Name }));", ProjectingBuilder)]
    [InlineData("_ = concrete.GetFirstAsync(spec => spec.OrderByDescending(e => e.Name), cancellationToken: default);", Builder)]
    [InlineData("repo.Count(spec => spec.All());", Builder)]
    public void ASingleLambda_BindsToTheOverloadItsBodyFits(string call, string parameter)
    {
        FirstParameterOfTheBoundOverload(call).Should().Be(parameter);
    }

    [Theory]
    [InlineData("archives.GetAll(a => a.All());")]
    [InlineData("repo.GetAll(e => default);")]
    [InlineData("concrete.GetAll(e => default);")]
    public void ALambdaBodyThatFitsBothConditionAndBuilder_IsAmbiguous(string call)
    {
        var (_, errors) = Compile(call);

        errors.Should().ContainSingle().Which.Id.Should().Be("CS0121", "both the condition and the builder lambda bind");
    }

    [Fact]
    public void NamingTheConditionParameter_ResolvesADefaultBody()
    {
        FirstParameterOfTheBoundOverload("repo.GetAll(condition: e => default);").Should().Be(Condition);
    }

    [Fact]
    public void AnEntityMemberNamedLikeABuilderMethod_StillWorksWithAnExplicitSpecification()
    {
        var (_, errors) = Compile("""
            archives.GetAll(Specification<Archive>.Where(a => a.All()));
            archives.GetAll((SpecificationBuilder<Archive> spec) => spec.All());
            archives.GetAll(condition: a => a.All());
            """);

        errors.Should().BeEmpty();
    }
}
