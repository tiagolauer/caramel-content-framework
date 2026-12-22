using System.Collections.Generic;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.IO;
using CaramelContentFramework.Core.Json;
using CaramelContentFramework.Core.Packs;

namespace CaramelContentFramework.Core.Content;

public interface IContentSection
{
    string Name { get; }

    void Read(IReadOnlyList<ObjectReader> entries, SectionContext context);
}

public sealed class SectionContext
{
    private readonly HashSet<string> claimedIds;

    public SectionContext(
        PackManifest manifest,
        string packRoot,
        IPackFileSystem fileSystem,
        DiagnosticBag diagnostics,
        PackContent content,
        HashSet<string> claimedIds)
    {
        Manifest = manifest;
        PackRoot = packRoot;
        FileSystem = fileSystem;
        Diagnostics = diagnostics;
        Content = content;
        this.claimedIds = claimedIds;
    }

    public PackManifest Manifest { get; }

    public string PackRoot { get; }

    public IPackFileSystem FileSystem { get; }

    public DiagnosticBag Diagnostics { get; }

    public PackContent Content { get; }

    public bool TryClaim(ContentId id) => claimedIds.Add(id.Global);

    public bool TryClaimKindId(string kindId) => claimedIds.Add(kindId);

    public string? ResolveAsset(ObjectReader reader, string field, string relativePath)
    {
        var resolved = PackPath.Resolve(FileSystem, PackRoot, relativePath);
        if (resolved.IsFailure)
        {
            reader.ReportInvalid(field, resolved.Error!);
            return null;
        }

        if (!FileSystem.FileExists(resolved.Value))
        {
            Diagnostics.Error(
                DiagnosticCodes.AssetNotFound,
                $"the file \"{relativePath}\" does not exist in the pack",
                new SourceLocation(reader.File, reader.ChildPath(field)));
            return null;
        }

        return resolved.Value;
    }
}
