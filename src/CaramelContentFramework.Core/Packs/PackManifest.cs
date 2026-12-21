using System.Collections.Generic;
using CaramelContentFramework.Core.Versioning;

namespace CaramelContentFramework.Core.Packs;

public sealed record PackDependency(string Id, VersionRange Version, bool Optional);

public sealed record LanguageDefinition(string Code, string NativeName);

public sealed record PackManifest(
    int Format,
    string Id,
    string Name,
    SemanticVersion Version,
    string Author,
    string Description,
    VersionRange Framework,
    IReadOnlyList<PackDependency> Dependencies,
    IReadOnlyList<string> ContentFiles,
    IReadOnlyList<LanguageDefinition> Languages)
{
    public bool UsesDefaultContentFiles => ContentFiles.Count == 0;

    public override string ToString() => $"{Name} {Version} ({Id})";
}
