using System.Collections.Generic;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Packs;

namespace CaramelContentFramework.Core.Loading;

public sealed record PackCandidate(PackManifest Manifest, string RootDirectory, string ManifestFile);

public sealed record RejectedPack(string Id, string ManifestFile, string Reason);

public sealed record LoadedPack(PackManifest Manifest, string RootDirectory, PackContent Content, int ErrorCount, int WarningCount);

public sealed record ResolutionResult(IReadOnlyList<PackCandidate> Ordered, IReadOnlyList<RejectedPack> Rejected);
