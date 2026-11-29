using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using RapidRepo.Analyzers.CodeFixes;
using System.Collections.Immutable;

namespace RapidRepo.Analyzers.Tests;

/// <summary>
/// Runs <see cref="RemovedReadOverloadAnalyzer"/> and <see cref="SpecificationRewriteCodeFixProvider"/> on samples
/// compiled against the 10.0 contract, in an in-memory workspace.
/// </summary>
internal static class CodeFixHarness
{
    private static readonly CodeFixProvider Provider = new SpecificationRewriteCodeFixProvider();

    /// <summary>Creates a document per source, in one project that references RapidRepo and EF Core.</summary>
    public static Document[] Documents(params string[] sources)
    {
        var workspace = new AdhocWorkspace();
        var project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "Sample",
            "Sample",
            LanguageNames.CSharp,
            compilationOptions: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable),
            parseOptions: new CSharpParseOptions(LanguageVersion.Latest),
            metadataReferences: SampleReferences.All));

        var solution = project.Solution;
        var ids = new List<DocumentId>();
        for (var i = 0; i < sources.Length; i++)
        {
            var id = DocumentId.CreateNewId(project.Id);
            solution = solution.AddDocument(id, $"Sample{i}.cs", SourceText.From(sources[i]));
            ids.Add(id);
        }

        return ids.Select(solution.GetDocument).Cast<Document>().ToArray();
    }

    /// <summary>Gets the RRMIG002 diagnostics of a project, ordered by position.</summary>
    public static async Task<ImmutableArray<Diagnostic>> DiagnosticsAsync(Project project)
    {
        var compilation = await project.GetCompilationAsync();
        var diagnostics = await compilation!
            .WithAnalyzers([new RemovedReadOverloadAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return [.. diagnostics.OrderBy(d => d.Location.SourceTree?.FilePath).ThenBy(d => d.Location.SourceSpan.Start)];
    }

    /// <summary>Gets the code actions offered for <paramref name="diagnostic"/>.</summary>
    public static async Task<IReadOnlyList<CodeAction>> ActionsAsync(Document document, Diagnostic diagnostic)
    {
        var actions = new List<CodeAction>();
        await Provider.RegisterCodeFixesAsync(new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action), CancellationToken.None));
        return actions;
    }

    /// <summary>Applies <paramref name="action"/> and returns the changed solution.</summary>
    public static async Task<Solution> ApplyAsync(CodeAction action)
    {
        var operations = await action.GetOperationsAsync(CancellationToken.None);
        return operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
    }

    /// <summary>Runs "Fix all" in <paramref name="scope"/>, with the builder form unless another action is named.</summary>
    public static async Task<Solution> FixAllAsync(
        Document document,
        FixAllScope scope,
        string equivalenceKey = SpecificationRewriteCodeFixProvider.BuilderKey)
    {
        var diagnostics = await DiagnosticsAsync(document.Project);
        var context = new FixAllContext(
            document,
            Provider,
            scope,
            equivalenceKey,
            [RemovedReadOverloadAnalyzer.DiagnosticId],
            new FixedDiagnostics(diagnostics),
            CancellationToken.None);

        var action = await Provider.GetFixAllProvider()!.GetFixAsync(context);
        return await ApplyAsync(action!);
    }

    /// <summary>Gets the errors of every document of the project.</summary>
    public static async Task<IReadOnlyList<Diagnostic>> ErrorsAsync(Project project) =>
        (await project.GetCompilationAsync())!.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();

    private sealed class FixedDiagnostics(ImmutableArray<Diagnostic> diagnostics) : FixAllContext.DiagnosticProvider
    {
        public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);

        public override async Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken)
        {
            var tree = await document.GetSyntaxTreeAsync(cancellationToken);
            return diagnostics.Where(d => d.Location.SourceTree == tree);
        }

        public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>([]);
    }
}
