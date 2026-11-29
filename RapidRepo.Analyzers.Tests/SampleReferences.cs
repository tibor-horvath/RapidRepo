using Microsoft.CodeAnalysis;

namespace RapidRepo.Analyzers.Tests;

/// <summary>
/// The references a test sample compiles against: the running framework, the RapidRepo contract and the EF Core
/// provider.
/// </summary>
internal static class SampleReferences
{
    public static readonly IReadOnlyList<MetadataReference> All =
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
}
