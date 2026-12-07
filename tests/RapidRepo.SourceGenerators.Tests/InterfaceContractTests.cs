using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RapidRepo.SourceGenerators.Tests;

/// <summary>
/// <c>[GenerateUnitOfWork]</c> on a <c>partial interface</c>: the application layer declares its unit of work and
/// custom repositories against core RapidRepo only, and the infrastructure class implements it.
/// </summary>
public class InterfaceContractTests
{
    /// <summary>The application project: entities, a custom repository and the unit-of-work interface.</summary>
    private const string Application = """
        namespace App.Domain
        {
            public class Household : RapidRepo.Entities.BaseEntity<System.Guid> { }
            public class Vehicle : RapidRepo.Entities.BaseEntity<long> { }
            public class FuelEntry : RapidRepo.Entities.BaseEntity<long> { }
        }

        namespace App.Repositories
        {
            public interface IFuelEntryRepository : RapidRepo.Repositories.Interfaces.IRepository<App.Domain.FuelEntry, long>
            {
                decimal TotalLitres();
            }
        }

        namespace App
        {
            using App.Domain;

            [RapidRepo.Attributes.GenerateUnitOfWork(typeof(Household), typeof(Vehicle), typeof(FuelEntry))]
            public partial interface IAppUnitOfWork : RapidRepo.UnitOfWork.IUnitOfWork<System.Guid>;
        }
        """;

    [Fact]
    public void AttributedInterface_DeclaresTheRepositoryProperties()
    {
        var (output, diagnostics, sources) = Generate(Application, CoreOnly);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty();

        sources.Should().ContainSingle().Which.HintName.Should().Be("App.IAppUnitOfWork.Repositories.g.cs");
        var iface = sources[0].Source;
        iface.Should().Contain("partial interface IAppUnitOfWork");
        iface.Should().Contain("IRepository<Household, Guid> Households { get; }");
        iface.Should().Contain("IRepository<Vehicle, long> Vehicles { get; }");
        iface.Should().Contain("global::App.Repositories.IFuelEntryRepository FuelEntries { get; }",
            "the custom repository replaces the entity source's generic one, as it does on a class");
        iface.Should().NotContain("IRepository<FuelEntry");
    }

    [Fact]
    public void ClassInAnotherAssembly_ImplementsTheInterface_WithoutAnyRepositoryWrittenByHand()
    {
        // The application compiles against the runtime and core RapidRepo only, so no EF Core type can appear in it.
        var application = BuildApplication();

        const string infrastructure = """
            namespace App.Infrastructure
            {
                [RapidRepo.Attributes.GenerateUnitOfWork]
                public abstract partial class AppUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<System.Guid>, App.IAppUnitOfWork
                {
                    protected AppUnitOfWork(System.IServiceProvider sp) : base(System.Guid.Empty, sp) { }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(infrastructure, [.. CoreOnly, application]);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty("the class must implement every generated member of the interface");

        sources.Should().ContainSingle("the class's own sources produce nothing, so it gets no interface of its own")
            .Which.HintName.Should().Be("App.Infrastructure.AppUnitOfWork.Repositories.g.cs");

        var cls = sources[0].Source;
        cls.Should().Contain("public global::RapidRepo.Repositories.Interfaces.IRepository<global::App.Domain.Household, global::System.Guid> Households => GetRepository<global::App.Domain.Household, global::System.Guid>();");
        cls.Should().Contain("public global::RapidRepo.Repositories.Interfaces.IRepository<global::App.Domain.Vehicle, long> Vehicles => GetRepository<global::App.Domain.Vehicle, long>();");
        cls.Should().Contain("public global::App.Repositories.IFuelEntryRepository FuelEntries => ResolveRepository<global::App.Repositories.IFuelEntryRepository>();");
    }

    [Fact]
    public void HandWrittenRepositoryProperties_OnTheInterface_AreImplemented_UnlessTheClassDoes()
    {
        var application = BuildApplication("""
            namespace App
            {
                [RapidRepo.Attributes.GenerateUnitOfWork]
                public partial interface IReportingUnitOfWork
                {
                    RapidRepo.Repositories.Interfaces.IReadOnlyRepository<App.Domain.Vehicle, long> VehicleReads { get; }
                    RapidRepo.Repositories.Interfaces.IReadOnlyRepository<App.Domain.Household, System.Guid> HouseholdReads { get; }
                    string Name { get; }
                }
            }
            """);

        const string infrastructure = """
            namespace App.Infrastructure
            {
                [RapidRepo.Attributes.GenerateUnitOfWork]
                public abstract partial class ReportingUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<System.Guid>, App.IReportingUnitOfWork
                {
                    protected ReportingUnitOfWork() : base(System.Guid.Empty) { }

                    public string Name => "reports";

                    public RapidRepo.Repositories.Interfaces.IReadOnlyRepository<App.Domain.Household, System.Guid> HouseholdReads =>
                        GetRepository<App.Domain.Household, System.Guid>();
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(infrastructure, [.. CoreOnly, application]);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty();

        var cls = sources.Should().ContainSingle().Which.Source;
        cls.Should().Contain("IReadOnlyRepository<global::App.Domain.Vehicle, long> VehicleReads => GetRepository<global::App.Domain.Vehicle, long>();");
        cls.Should().NotContain("HouseholdReads", "the class implements it by hand");
        cls.Should().NotContain(" Name ", "a property of another type is left to the class");
    }

    [Fact]
    public void InterfaceAndClass_InTheSameAssembly_ImplementTheGeneratedProperties()
    {
        var source = Application + """
            namespace App.Infrastructure
            {
                [RapidRepo.Attributes.GenerateUnitOfWork]
                public abstract partial class AppUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<System.Guid>, App.IAppUnitOfWork
                {
                    protected AppUnitOfWork(System.IServiceProvider sp) : base(System.Guid.Empty, sp) { }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(source, CoreOnly);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty("the generator cannot see the interface's generated part, so it discovers it again");

        var cls = sources.Single(s => s.HintName == "App.Infrastructure.AppUnitOfWork.Repositories.g.cs").Source;
        cls.Should().Contain("Households => GetRepository<Household, Guid>();");
        cls.Should().Contain("FuelEntries => ResolveRepository<global::App.Repositories.IFuelEntryRepository>();");
    }

    [Fact]
    public void ClassSources_AndInterface_Merge_WhenTheyAgree()
    {
        var application = BuildApplication();

        const string infrastructure = """
            namespace App.Infrastructure
            {
                public class AuditEntry : RapidRepo.Entities.BaseEntity<long> { }

                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(App.Domain.Vehicle), typeof(AuditEntry))]
                public abstract partial class AppUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<System.Guid>, App.IAppUnitOfWork
                {
                    protected AppUnitOfWork(System.IServiceProvider sp) : base(System.Guid.Empty, sp) { }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(infrastructure, [.. CoreOnly, application]);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty();

        // The class's own interface keeps only what its own sources produce, as before.
        var own = sources.Single(s => s.HintName == "App.Infrastructure.IAppUnitOfWorkRepositories.g.cs").Source;
        own.Should().Contain("Vehicles").And.Contain("AuditEntries").And.NotContain("Households");

        var cls = sources.Single(s => s.HintName == "App.Infrastructure.AppUnitOfWork.Repositories.g.cs").Source;
        cls.Should().Contain("public IRepository<Vehicle, long> Vehicles => GetRepository<Vehicle, long>();",
            "the class's own property and the interface's agree, so one property implements both");
        cls.Split('\n').Count(l => l.Contains(" Vehicles ")).Should().Be(1);
        cls.Should().Contain(" Households => ");
        cls.Should().Contain(" AuditEntries => ");
    }

    [Fact]
    public void ClassEntitySource_AndInterfaceCustomRepository_ForTheSameEntity_ImplementBoth()
    {
        // The usual migration: the class keeps its own source, and implements its own generated interface as well as
        // the application's, which uses a custom repository the class's assembly cannot discover.
        var application = BuildApplication();

        const string infrastructure = """
            namespace App.Infrastructure
            {
                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(App.Domain.FuelEntry))]
                public abstract partial class AppUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<System.Guid>, App.IAppUnitOfWork, IAppUnitOfWorkRepositories
                {
                    protected AppUnitOfWork(System.IServiceProvider sp) : base(System.Guid.Empty, sp) { }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(infrastructure, [.. CoreOnly, application]);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty();

        var own = sources.Single(s => s.HintName == "App.Infrastructure.IAppUnitOfWorkRepositories.g.cs").Source;
        own.Should().Contain("IRepository<FuelEntry, long> FuelEntries { get; }", "the class's own interface is unchanged");

        var cls = sources.Single(s => s.HintName == "App.Infrastructure.AppUnitOfWork.Repositories.g.cs").Source;
        cls.Should().Contain("public IRepository<FuelEntry, long> FuelEntries => GetRepository<FuelEntry, long>();",
            "the class's own property stays as it was");
        cls.Should().Contain("global::App.Repositories.IFuelEntryRepository global::App.IAppUnitOfWork.FuelEntries => ResolveRepository<global::App.Repositories.IFuelEntryRepository>();",
            "the interface gets the custom repository it declares");
    }

    [Fact]
    public void ClassSources_AndInterface_WithDifferentRepositoryTypes_ForTheSameEntity_ImplementBoth()
    {
        var application = BuildApplication("""
            namespace App
            {
                [RapidRepo.Attributes.GenerateUnitOfWork]
                public partial interface IReportingUnitOfWork
                {
                    RapidRepo.Repositories.Interfaces.IReadOnlyRepository<App.Domain.Vehicle, long> Vehicles { get; }
                }
            }
            """);

        const string infrastructure = """
            namespace App.Infrastructure
            {
                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(App.Domain.Vehicle))]
                public abstract partial class ReportingUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<System.Guid>, App.IReportingUnitOfWork
                {
                    protected ReportingUnitOfWork() : base(System.Guid.Empty) { }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(infrastructure, [.. CoreOnly, application]);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty();

        var cls = sources.Single(s => s.HintName == "App.Infrastructure.ReportingUnitOfWork.Repositories.g.cs").Source;
        cls.Should().Contain("public IRepository<Vehicle, long> Vehicles => ");
        cls.Should().Contain("global::RapidRepo.Repositories.Interfaces.IReadOnlyRepository<global::App.Domain.Vehicle, long> global::App.IReportingUnitOfWork.Vehicles => GetRepository<global::App.Domain.Vehicle, long>();");
    }

    [Fact]
    public void ClassSources_AndInterface_WithDifferentEntities_EmitRRUOW002()
    {
        var application = BuildApplication("""
            namespace App
            {
                [RapidRepo.Attributes.GenerateUnitOfWork]
                public partial interface IReportingUnitOfWork
                {
                    RapidRepo.Repositories.Interfaces.IReadOnlyRepository<App.Domain.Household, System.Guid> Vehicles { get; }
                }
            }
            """);

        const string infrastructure = """
            namespace App.Infrastructure
            {
                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(App.Domain.Vehicle))]
                public abstract partial class ReportingUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<System.Guid>, App.IReportingUnitOfWork
                {
                    protected ReportingUnitOfWork() : base(System.Guid.Empty) { }
                }
            }
            """;

        var (_, diagnostics, _) = Generate(infrastructure, [.. CoreOnly, application]);

        diagnostics.Should().ContainSingle(d => d.Id == "RRUOW002")
            .Which.GetMessage().Should().Contain("'Vehicles'");
    }

    [Fact]
    public void InterfaceProperty_DeclaredByHand_IsNotGeneratedAgain()
    {
        const string source = """
            namespace App
            {
                public class Vehicle : RapidRepo.Entities.BaseEntity<long> { }
                public class Household : RapidRepo.Entities.BaseEntity<long> { }

                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(Vehicle), typeof(Household))]
                public partial interface IAppUnitOfWork
                {
                    RapidRepo.Repositories.Interfaces.IRepository<Vehicle, long> Vehicles { get; }
                }

                [RapidRepo.Attributes.GenerateUnitOfWork]
                public abstract partial class AppUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<System.Guid>, IAppUnitOfWork
                {
                    protected AppUnitOfWork() : base(System.Guid.Empty) { }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(source, CoreOnly);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty("neither the interface nor the class may declare Vehicles twice");

        var iface = sources.Single(s => s.HintName == "App.IAppUnitOfWork.Repositories.g.cs").Source;
        iface.Should().NotContain(" Vehicles ").And.Contain(" Households ");
    }

    [Fact]
    public void InterfaceProperty_DeclaredByHand_WithAnotherType_EmitsRRUOW002()
    {
        const string source = """
            namespace App
            {
                public class Vehicle : RapidRepo.Entities.BaseEntity<long> { }

                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(Vehicle))]
                public partial interface IAppUnitOfWork
                {
                    RapidRepo.Repositories.Interfaces.IReadOnlyRepository<Vehicle, long> Vehicles { get; }
                }
            }
            """;

        var (output, diagnostics, _) = Generate(source, CoreOnly);

        diagnostics.Should().ContainSingle(d => d.Id == "RRUOW002").Which.GetMessage().Should().Contain("'Vehicles'");
        Errors(output).Should().BeEmpty("the generated part leaves the declared name alone");
    }

    [Fact]
    public void InterfaceProperty_WithASetter_IsLeftToTheClass()
    {
        var application = BuildApplication("""
            namespace App
            {
                [RapidRepo.Attributes.GenerateUnitOfWork]
                public partial interface IReportingUnitOfWork
                {
                    RapidRepo.Repositories.Interfaces.IReadOnlyRepository<App.Domain.Vehicle, long> Vehicles { get; set; }
                }
            }
            """);

        const string infrastructure = """
            namespace App.Infrastructure
            {
                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(App.Domain.Household))]
                public abstract partial class ReportingUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<System.Guid>, App.IReportingUnitOfWork
                {
                    protected ReportingUnitOfWork() : base(System.Guid.Empty) { }

                    public RapidRepo.Repositories.Interfaces.IReadOnlyRepository<App.Domain.Vehicle, long> Vehicles { get; set; } = null!;
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(infrastructure, [.. CoreOnly, application]);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty();
        sources.Single(s => s.HintName == "App.Infrastructure.ReportingUnitOfWork.Repositories.g.cs").Source
            .Should().NotContain("Vehicles", "a get-only implementation cannot implement a setter");
    }

    [Fact]
    public void InterfaceProperty_NamedLikeAKeyword_IsEscaped()
    {
        var application = BuildApplication("""
            namespace App
            {
                [RapidRepo.Attributes.GenerateUnitOfWork]
                public partial interface IEventUnitOfWork
                {
                    RapidRepo.Repositories.Interfaces.IReadOnlyRepository<App.Domain.Vehicle, long> @event { get; }
                }
            }
            """);

        const string infrastructure = """
            namespace App.Infrastructure
            {
                [RapidRepo.Attributes.GenerateUnitOfWork]
                public abstract partial class EventUnitOfWork : RapidRepo.UnitOfWork.UnitOfWorkBase<System.Guid>, App.IEventUnitOfWork
                {
                    protected EventUnitOfWork() : base(System.Guid.Empty) { }
                }
            }
            """;

        var (output, diagnostics, sources) = Generate(infrastructure, [.. CoreOnly, application]);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty();
        sources.Should().ContainSingle().Which.Source.Should().Contain(" @event => ");
    }

    [Fact]
    public void GenericInterface_WithVariance_KeepsItInTheGeneratedPart()
    {
        const string source = """
            namespace App
            {
                public class Vehicle : RapidRepo.Entities.BaseEntity<long> { }

                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(Vehicle))]
                public partial interface IAppUnitOfWork<out TTag>;
            }
            """;

        var (output, diagnostics, sources) = Generate(source, CoreOnly);

        diagnostics.Should().BeEmpty();
        Errors(output).Should().BeEmpty("every part of a partial interface must repeat the variance");
        sources.Should().ContainSingle().Which.Source.Should().Contain("partial interface IAppUnitOfWork<out TTag>");
    }

    [Fact]
    public void DbContextSource_OnAnInterface_EmitsRRUOW007()
    {
        const string source = """
            namespace App
            {
                public class Vehicle : RapidRepo.Entities.BaseEntity<long> { }

                public class AppDbContext : Microsoft.EntityFrameworkCore.DbContext
                {
                    public Microsoft.EntityFrameworkCore.DbSet<Vehicle> Vehicles { get; set; } = null!;
                }

                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(AppDbContext))]
                public partial interface IAppUnitOfWork;
            }
            """;

        var (_, diagnostics, sources) = Generate(source, GeneratorHarness.Default);

        diagnostics.Should().ContainSingle(d => d.Id == "RRUOW007" && d.Severity == DiagnosticSeverity.Error)
            .Which.GetMessage().Should().Contain("'AppDbContext'").And.Contain("'IAppUnitOfWork'");
        sources.Should().BeEmpty();
    }

    [Fact]
    public void Interface_ThatIsNotPartial_EmitsRRUOW003()
    {
        const string source = """
            namespace App
            {
                public class Vehicle : RapidRepo.Entities.BaseEntity<long> { }

                [RapidRepo.Attributes.GenerateUnitOfWork(typeof(Vehicle))]
                public interface IAppUnitOfWork;
            }
            """;

        var (_, diagnostics, sources) = Generate(source, CoreOnly);

        diagnostics.Should().ContainSingle(d => d.Id == "RRUOW003");
        sources.Should().BeEmpty();
    }

    private static IReadOnlyList<MetadataReference> CoreOnly { get; } =
        [.. GeneratorHarness.FullRuntime, GeneratorHarness.CoreReference];

    /// <summary>Compiles the application project, generator included, into a reference for infrastructure.</summary>
    private static MetadataReference BuildApplication(string extra = "")
    {
        var compilation = CSharpCompilation.Create(
            "App",
            [CSharpSyntaxTree.ParseText(Application + extra)],
            CoreOnly,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                .WithNullableContextOptions(NullableContextOptions.Enable));

        CSharpGeneratorDriver.Create(new UnitOfWorkGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics);

        generatorDiagnostics.Should().BeEmpty();

        using var stream = new MemoryStream();
        var emit = output.Emit(stream);
        emit.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    private static (Compilation Output, IReadOnlyList<Diagnostic> Diagnostics, IReadOnlyList<(string HintName, string Source)> Sources)
        Generate(string source, IEnumerable<MetadataReference> references)
    {
        var compilation = GeneratorHarness.Compile(source, references);

        var driver = CSharpGeneratorDriver.Create(new UnitOfWorkGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);

        var result = driver.GetRunResult().Results[0];
        return (output, result.Diagnostics, result.GeneratedSources.Select(s => (s.HintName, s.SourceText.ToString())).ToList());
    }

    private static IEnumerable<Diagnostic> Errors(Compilation output) =>
        output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error);
}
