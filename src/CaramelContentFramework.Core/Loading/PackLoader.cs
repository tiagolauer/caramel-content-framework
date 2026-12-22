using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.IO;
using CaramelContentFramework.Core.Localization;
using CaramelContentFramework.Core.Packs;
using CaramelContentFramework.Core.Versioning;

namespace CaramelContentFramework.Core.Loading;

public sealed class PackLoader
{
    private const int ContentSearchDepth = 3;
    private const int TranslationSearchDepth = 0;

    private readonly IPackFileSystem fileSystem;
    private readonly SemanticVersion frameworkVersion;
    private readonly ContentFileReader contentReader;

    public PackLoader(IPackFileSystem fileSystem, SemanticVersion frameworkVersion, ContentFileReader contentReader)
    {
        this.fileSystem = fileSystem;
        this.frameworkVersion = frameworkVersion;
        this.contentReader = contentReader;
    }

    public LoadReport Load(string searchRoot)
    {
        var diagnostics = new DiagnosticBag();
        var localization = new LocalizationCatalog();
        var rejected = new List<RejectedPack>();

        var candidates = Discover(searchRoot, diagnostics, rejected);
        var accepted = RejectDuplicates(candidates, diagnostics, rejected);
        accepted = RejectIncompatibleFramework(accepted, diagnostics, rejected);
        var resolution = DependencyResolver.Resolve(accepted, diagnostics);
        rejected.AddRange(resolution.Rejected);

        var claimedIds = new HashSet<string>(StringComparer.Ordinal);
        var loaded = resolution.Ordered
            .Select(candidate => LoadPack(candidate, diagnostics, localization, claimedIds))
            .ToArray();

        return new LoadReport(loaded, rejected, diagnostics, localization);
    }

    private IReadOnlyList<PackCandidate> Discover(string searchRoot, DiagnosticBag diagnostics, List<RejectedPack> rejected)
    {
        if (!fileSystem.DirectoryExists(searchRoot))
        {
            diagnostics.Info(DiagnosticCodes.NoPacksFound, $"no content packs: the folder {searchRoot} does not exist");
            return Array.Empty<PackCandidate>();
        }

        var manifests = fileSystem
            .FindFiles(searchRoot, PackRules.ManifestFileName, PackRules.MaxDiscoveryDepth)
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
        if (manifests.Length == 0)
        {
            diagnostics.Info(DiagnosticCodes.NoPacksFound, $"no content packs found under {searchRoot}");
            return Array.Empty<PackCandidate>();
        }

        var candidates = new List<PackCandidate>();
        foreach (var manifestFile in manifests)
        {
            var text = fileSystem.ReadAllText(manifestFile);
            if (text.IsFailure)
            {
                diagnostics.Error(DiagnosticCodes.FileUnreadable, text.Error!, new SourceLocation(manifestFile));
                rejected.Add(new RejectedPack(manifestFile, manifestFile, "the manifest cannot be read"));
                continue;
            }

            var manifest = PackManifestParser.Parse(text.Value, manifestFile, diagnostics);
            if (manifest is null)
            {
                rejected.Add(new RejectedPack(manifestFile, manifestFile, "the manifest has errors"));
                continue;
            }

            candidates.Add(new PackCandidate(manifest, fileSystem.GetDirectoryName(manifestFile), manifestFile));
        }

        return candidates;
    }

    private static IReadOnlyList<PackCandidate> RejectDuplicates(
        IReadOnlyList<PackCandidate> candidates,
        DiagnosticBag diagnostics,
        List<RejectedPack> rejected)
    {
        var accepted = new List<PackCandidate>();
        foreach (var group in candidates.GroupBy(candidate => candidate.Manifest.Id, StringComparer.Ordinal))
        {
            var copies = group.ToArray();
            if (copies.Length == 1)
            {
                accepted.Add(copies[0]);
                continue;
            }

            var folders = string.Join(" and ", copies.Select(copy => copy.RootDirectory));
            foreach (var copy in copies)
            {
                var reason = $"the pack is installed more than once ({folders}); keep only one copy";
                diagnostics.Error(DiagnosticCodes.DuplicatePack, $"{copy.Manifest.Id} is not loaded: {reason}", new SourceLocation(copy.ManifestFile));
                rejected.Add(new RejectedPack(copy.Manifest.Id, copy.ManifestFile, reason));
            }
        }

        return accepted;
    }

    private IReadOnlyList<PackCandidate> RejectIncompatibleFramework(
        IReadOnlyList<PackCandidate> candidates,
        DiagnosticBag diagnostics,
        List<RejectedPack> rejected)
    {
        var accepted = new List<PackCandidate>();
        foreach (var candidate in candidates)
        {
            if (candidate.Manifest.Framework.IsSatisfiedBy(frameworkVersion))
            {
                accepted.Add(candidate);
                continue;
            }

            var reason = $"it needs Caramel Content Framework {candidate.Manifest.Framework}, but {frameworkVersion} is installed";
            diagnostics.Error(DiagnosticCodes.FrameworkVersionMismatch, $"{candidate.Manifest.Id} is not loaded: {reason}", new SourceLocation(candidate.ManifestFile));
            rejected.Add(new RejectedPack(candidate.Manifest.Id, candidate.ManifestFile, reason));
        }

        return accepted;
    }

    private LoadedPack LoadPack(
        PackCandidate candidate,
        DiagnosticBag diagnostics,
        LocalizationCatalog localization,
        HashSet<string> claimedIds)
    {
        var packDiagnostics = new DiagnosticBag();
        var content = new PackContent();
        var context = new SectionContext(candidate.Manifest, candidate.RootDirectory, fileSystem, packDiagnostics, content, claimedIds);

        foreach (var file in ContentFilesOf(candidate, packDiagnostics))
        {
            var text = fileSystem.ReadAllText(file);
            if (text.IsFailure)
            {
                packDiagnostics.Error(DiagnosticCodes.FileUnreadable, text.Error!, new SourceLocation(file));
                continue;
            }

            contentReader.Read(text.Value, file, context);
        }

        LoadTranslations(candidate, packDiagnostics, localization);

        diagnostics.AddRange(packDiagnostics.All);
        diagnostics.Info(
            DiagnosticCodes.PackLoaded,
            $"{candidate.Manifest}: {content.Items.Count} item(s), {content.Desserts.Count} dessert(s), {packDiagnostics.ErrorCount} error(s), {packDiagnostics.WarningCount} warning(s)",
            new SourceLocation(candidate.ManifestFile));

        return new LoadedPack(candidate.Manifest, candidate.RootDirectory, content, packDiagnostics.ErrorCount, packDiagnostics.WarningCount);
    }

    private IEnumerable<string> ContentFilesOf(PackCandidate candidate, DiagnosticBag diagnostics)
    {
        if (candidate.Manifest.UsesDefaultContentFiles)
        {
            var directory = fileSystem.Combine(candidate.RootDirectory, PackRules.ContentDirectory);
            return fileSystem.DirectoryExists(directory)
                ? fileSystem.FindFiles(directory, PackRules.ContentFilePattern, ContentSearchDepth).OrderBy(path => path, StringComparer.Ordinal).ToArray()
                : Array.Empty<string>();
        }

        var files = new List<string>();
        foreach (var relative in candidate.Manifest.ContentFiles)
        {
            var resolved = PackPath.Resolve(fileSystem, candidate.RootDirectory, relative);
            if (resolved.IsFailure)
            {
                diagnostics.Error(DiagnosticCodes.UnsafePath, resolved.Error!, new SourceLocation(candidate.ManifestFile, "$.content"));
                continue;
            }

            if (!fileSystem.FileExists(resolved.Value))
            {
                diagnostics.Error(DiagnosticCodes.AssetNotFound, $"the content file \"{relative}\" does not exist in the pack", new SourceLocation(candidate.ManifestFile, "$.content"));
                continue;
            }

            files.Add(resolved.Value);
        }

        return files;
    }

    private void LoadTranslations(PackCandidate candidate, DiagnosticBag diagnostics, LocalizationCatalog localization)
    {
        foreach (var language in candidate.Manifest.Languages)
        {
            localization.AddLanguage(candidate.Manifest.Id, language, diagnostics, new SourceLocation(candidate.ManifestFile, "$.languages"));
        }

        var directory = fileSystem.Combine(candidate.RootDirectory, PackRules.TranslationsDirectory);
        if (!fileSystem.DirectoryExists(directory))
        {
            return;
        }

        var files = fileSystem.FindFiles(directory, PackRules.ContentFilePattern, TranslationSearchDepth).OrderBy(path => path, StringComparer.Ordinal);
        foreach (var file in files)
        {
            var code = fileSystem.GetFileNameWithoutExtension(file).ToLowerInvariant();
            if (!PackRules.LanguageCodePattern.IsMatch(code))
            {
                diagnostics.Error(DiagnosticCodes.InvalidLanguageCode, $"\"{code}\" is not a language code; name the file like pt.json or zh-hans.json", new SourceLocation(file));
                continue;
            }

            var text = fileSystem.ReadAllText(file);
            if (text.IsFailure)
            {
                diagnostics.Error(DiagnosticCodes.FileUnreadable, text.Error!, new SourceLocation(file));
                continue;
            }

            var entries = TranslationFileReader.Read(text.Value, file, diagnostics);
            localization.AddEntries(candidate.Manifest.Id, code, entries, diagnostics, new SourceLocation(file));
        }
    }
}
