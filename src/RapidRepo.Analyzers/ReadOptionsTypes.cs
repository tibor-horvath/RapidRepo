using Microsoft.CodeAnalysis;

namespace RapidRepo.Analyzers;

/// <summary>The read-options types RRMIG003 and RRMIG004 look for.</summary>
internal sealed class ReadOptionsTypes
{
    private ReadOptionsTypes(INamedTypeSymbol readOptions, INamedTypeSymbol readOptionsOfT, INamedTypeSymbol efReadOptions)
    {
        ReadOptions = readOptions;
        ReadOptionsOfT = readOptionsOfT;
        EfReadOptions = efReadOptions;
    }

    public INamedTypeSymbol ReadOptions { get; }
    public INamedTypeSymbol ReadOptionsOfT { get; }
    public INamedTypeSymbol EfReadOptions { get; }

    /// <summary>The types, or <see langword="null"/> when the compilation lacks any of them.</summary>
    public static ReadOptionsTypes? From(Compilation compilation) =>
        compilation.GetTypeByMetadataName("RapidRepo.Repositories.ReadOptions") is { } readOptions
        && compilation.GetTypeByMetadataName("RapidRepo.Repositories.ReadOptions`1") is { } readOptionsOfT
        && compilation.GetTypeByMetadataName("RapidRepo.EntityFrameworkCore.EfReadOptions`1") is { } efReadOptions
            ? new ReadOptionsTypes(readOptions, readOptionsOfT, efReadOptions)
            : null;
}
