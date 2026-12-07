using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RapidRepo.SourceGenerators.Tests;

/// <summary>
/// The generated partial class has to join the class it completes, whatever its accessibility, nesting or type
/// parameters, and custom repository types have to bind however their names collide.
/// </summary>
/// <remarks>
/// The unit-of-work classes are <c>abstract</c> so they need no provider: the tests compile the generated output and
/// <c>UnitOfWorkBase</c> leaves repository creation to the provider.
/// </remarks>
public class GeneratedClassShapeTests
{
    private const string Entities = """
        namespace Shop.Catalog
        {
            public class Product : RapidRepo.Entities.BaseEntity<int> { }
            public class Order : RapidRepo.Entities.BaseEntity<long> { }
            public class Invoice : RapidRepo.Entities.BaseEntity<long> { }
        }
        """;

    [Theory]
    [InlineData("internal", "internal partial class ShopUnitOfWork", Accessibility.Internal)]
    [InlineData("public", "public partial class ShopUnitOfWork", Accessibility.Public)]
    [InlineData("", "public partial class ShopUnitOfWork", Accessibility.Public)]
    public void TopLevelClass_GeneratedPartRepeatsItsAccessibility(string modifier, string expectedDeclaration, Accessibility expected)
    {
        var source = Entities + $$"""
            namespace Shop
            {
                using RapidRepo.Attributes;

                [GenerateUnitOfWork(typeof(Shop.Catalog.Product))]
                {{modifier}} abstract partial class ShopUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<int>
                {
                    protected ShopUnitOfWork() : base(0) { }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(source);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty();
        FindSource(sources, "ShopUnitOfWork.Repositories").Should().Contain(expectedDeclaration);
        output.GetTypeByMetadataName("Shop.ShopUnitOfWork")!.DeclaredAccessibility.Should().Be(expected,
            "a class with no modifier of its own was made public by the generated part, and must stay public");
    }

    [Fact]
    public void NestedClass_IsGeneratedInsideItsContainingTypes()
    {
        var source = Entities + """
            namespace Shop
            {
                using RapidRepo.Attributes;

                public static partial class Modules
                {
                    public partial record Sales
                    {
                        [GenerateUnitOfWork(typeof(Shop.Catalog.Order))]
                        internal abstract partial class SalesUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<int>
                        {
                            protected SalesUnitOfWork() : base(0) { }
                        }
                    }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(source);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty();

        var hint = sources.Single(s => s.HintName.Contains("SalesUnitOfWork.Repositories")).HintName;
        hint.Should().Be("Shop.Modules.Sales.SalesUnitOfWork.Repositories.g.cs");

        var cls = FindSource(sources, "SalesUnitOfWork.Repositories");
        cls.Should().Contain("partial class Modules");
        cls.Should().Contain("partial record Sales");
        cls.Should().Contain("internal partial class SalesUnitOfWork");

        output.GetTypeByMetadataName("Shop.Modules+Sales+SalesUnitOfWork")!
            .GetMembers("Orders").Should().ContainSingle();
    }

    [Fact]
    public void NestedClass_InANonPartialType_EmitsRRUOW006()
    {
        var source = Entities + """
            namespace Shop
            {
                using RapidRepo.Attributes;

                public static class Modules
                {
                    [GenerateUnitOfWork(typeof(Shop.Catalog.Order))]
                    public abstract partial class SalesUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<int>
                    {
                        protected SalesUnitOfWork() : base(0) { }
                    }
                }
            }
            """;

        var (_, diagnostics, sources) = Generate(source);

        diagnostics.Should().ContainSingle(d => d.Id == "RRUOW006" && d.Severity == DiagnosticSeverity.Error)
            .Which.GetMessage().Should().Contain("'Modules'");
        sources.Should().BeEmpty();
    }

    [Fact]
    public void GenericClass_IsGeneratedWithItsTypeParameters()
    {
        var source = Entities + """
            namespace Shop
            {
                using RapidRepo.Attributes;

                [GenerateUnitOfWork(typeof(Shop.Catalog.Product), RepositoriesInterfaceName = "IGenericShopRepositories")]
                public abstract partial class ShopUnitOfWork<TUserKey> : RapidRepo.UnitOfWork.UnitOfWorkBase<TUserKey>
                    where TUserKey : struct
                {
                    protected ShopUnitOfWork(TUserKey user) : base(user) { }
                }

                [GenerateUnitOfWork(typeof(Shop.Catalog.Order))]
                public abstract partial class ShopUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<int>
                {
                    protected ShopUnitOfWork() : base(0) { }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(source);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty();
        sources.Select(s => s.HintName).Should().Contain(["Shop.ShopUnitOfWork`1.Repositories.g.cs", "Shop.ShopUnitOfWork.Repositories.g.cs"]);
        FindSource(sources, "ShopUnitOfWork`1.Repositories").Should().Contain("public partial class ShopUnitOfWork<TUserKey>");
    }

    [Fact]
    public void CustomRepositories_WithTheSameName_InDifferentNamespaces_Bind()
    {
        var source = Entities + """
            namespace Shop.Sales
            {
                public interface IOrderRepository : RapidRepo.Repositories.Interfaces.IRepository<Shop.Catalog.Order, long> { }
            }

            namespace Shop.Billing
            {
                [RapidRepo.Attributes.UnitOfWorkProperty("Invoices")]
                public interface IOrderRepository : RapidRepo.Repositories.Interfaces.IRepository<Shop.Catalog.Invoice, long> { }
            }

            namespace Shop
            {
                [RapidRepo.Attributes.GenerateUnitOfWork]
                public abstract partial class ShopUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<int>
                {
                    protected ShopUnitOfWork() : base(0) { }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(source);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty("both namespaces are imported, so a short name would be ambiguous");

        var cls = FindSource(sources, "ShopUnitOfWork.Repositories");
        cls.Should().Contain("public global::Shop.Sales.IOrderRepository Orders => ResolveRepository<global::Shop.Sales.IOrderRepository>();");
        cls.Should().Contain("public global::Shop.Billing.IOrderRepository Invoices => ResolveRepository<global::Shop.Billing.IOrderRepository>();");
    }

    [Fact]
    public void TwoCustomRepositories_ForTheSameEntity_EmitRRUOW005_AndKeepTheLaterOne()
    {
        var source = Entities + """
            namespace Shop
            {
                using RapidRepo.Repositories.Interfaces;
                using Shop.Catalog;

                public interface IOrderRepository : IRepository<Order, long> { }
                public interface IOrderReadRepository : IReadOnlyRepository<Order, long> { }

                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(Order))]
                public abstract partial class ShopUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<int>
                {
                    protected ShopUnitOfWork() : base(0) { }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(source);

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("RRUOW005");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Info, "an existing build must not start failing");
        diagnostic.GetMessage().Should().Contain("'IOrderRepository' and 'IOrderReadRepository'");
        Errors(output).Should().BeEmpty();

        // The same choice as before the diagnostic existed: the interface declared later wins.
        var cls = FindSource(sources, "ShopUnitOfWork.Repositories");
        cls.Should().Contain("ResolveRepository<global::Shop.IOrderReadRepository>()");
        cls.Should().NotContain("global::Shop.IOrderRepository");
    }

    [Fact]
    public void ClassProperties_AreWrittenInTheSameOrderAsTheInterface()
    {
        // An ordinal sort puts TodoSharedWith before Todos ('S' < 's'); the generator has always written Todos first.
        const string source = """
            namespace Shop
            {
                public class Todo : RapidRepo.Entities.BaseEntity<int> { }
                public class TodoSharedWith : RapidRepo.Entities.BaseEntity<int> { }

                [RapidRepo.Attributes.UnitOfWorkProperty("TodoSharedWith")]
                public interface ITodoSharedWithRepository : RapidRepo.Repositories.Interfaces.IRepository<TodoSharedWith, int> { }

                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(Todo))]
                public abstract partial class ShopUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<int>
                {
                    protected ShopUnitOfWork() : base(0) { }
                }
            }
            """;

        var (_, diagnostics, sources) = Generate(source);

        diagnostics.Should().BeEmpty();

        static IEnumerable<string> Names(string generated) =>
            generated.Split('\n').Select(l => l.Trim()).Where(l => l.Contains(" Todo")).Select(l => l.Contains("TodoSharedWith") ? "TodoSharedWith" : "Todos");

        var expected = new[] { "Todos", "TodoSharedWith" };
        Names(FindSource(sources, "IShopUnitOfWorkRepositories")).Should().Equal(expected);
        Names(FindSource(sources, "ShopUnitOfWork.Repositories")).Should().Equal(expected);
    }

    private static (Compilation Output, IReadOnlyList<Diagnostic> Diagnostics, IReadOnlyList<(string HintName, string Source)> Sources)
        Generate(string source)
    {
        var compilation = GeneratorHarness.Compile(source, [.. GeneratorHarness.FullRuntime, GeneratorHarness.CoreReference]);

        var driver = CSharpGeneratorDriver.Create(new UnitOfWorkGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);

        var result = driver.GetRunResult().Results[0];
        return (output, result.Diagnostics, result.GeneratedSources.Select(s => (s.HintName, s.SourceText.ToString())).ToList());
    }

    private static IEnumerable<Diagnostic> Errors(Compilation output) =>
        output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error);

    private static string FindSource(IReadOnlyList<(string HintName, string Source)> sources, string hintNameContains) =>
        GeneratorHarness.FindSource(sources, hintNameContains);
}
