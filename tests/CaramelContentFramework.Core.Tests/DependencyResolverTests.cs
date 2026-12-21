using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Versioning;
using Xunit;
using static CaramelContentFramework.Core.Tests.PackFixtures;

namespace CaramelContentFramework.Core.Tests;

public sealed class DependencyResolverTests
{
    private static LoadReport Load(InMemoryFileSystem fileSystem) =>
        new PackLoader(fileSystem, SemanticVersion.Parse("0.1.0").Value, ContentFileReader.CreateDefault()).Load(Root);

    private static string Needs(string id, string version = "*", bool optional = false) =>
        $$"""[ { "id": "{{id}}", "version": "{{version}}", "optional": {{(optional ? "true" : "false")}} } ]""";

    [Fact]
    public void LoadsDependenciesFirst()
    {
        var fileSystem = PackWith("A", Manifest("aaa.addon", dependencies: Needs("zzz.base")))
            .With($"{Root}/Z/ccf-pack.json", Manifest("zzz.base"));

        var report = Load(fileSystem);

        Assert.Equal(new[] { "zzz.base", "aaa.addon" }, report.Packs.Select(pack => pack.Manifest.Id));
    }

    [Fact]
    public void RejectsMissingDependencyAndItsDependents()
    {
        var fileSystem = PackWith("A", Manifest("aaa.one", dependencies: Needs("bbb.missing")))
            .With($"{Root}/B/ccf-pack.json", Manifest("ccc.two", dependencies: Needs("aaa.one")));

        var report = Load(fileSystem);

        Assert.Empty(report.Packs);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.MissingDependency);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.DependencyRejected);
    }

    [Fact]
    public void RejectsWrongDependencyVersion()
    {
        var fileSystem = PackWith("A", Manifest("aaa.addon", dependencies: Needs("zzz.base", "^2.0.0")))
            .With($"{Root}/Z/ccf-pack.json", Manifest("zzz.base", "1.4.0"));

        var report = Load(fileSystem);

        Assert.Equal("zzz.base", Assert.Single(report.Packs).Manifest.Id);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.DependencyVersionMismatch);
    }

    [Fact]
    public void RejectsCycles()
    {
        var fileSystem = PackWith("A", Manifest("aaa.one", dependencies: Needs("bbb.two")))
            .With($"{Root}/B/ccf-pack.json", Manifest("bbb.two", dependencies: Needs("aaa.one")))
            .With($"{Root}/C/ccf-pack.json", Manifest("ccc.free"));

        var report = Load(fileSystem);

        Assert.Equal("ccc.free", Assert.Single(report.Packs).Manifest.Id);
        Assert.Equal(2, report.Diagnostics.All.Count(diagnostic => diagnostic.Code == DiagnosticCodes.DependencyCycle));
    }

    [Fact]
    public void LoadsWithoutMissingOptionalDependency()
    {
        var fileSystem = PackWith("A", Manifest("aaa.addon", dependencies: Needs("zzz.extra", optional: true)));

        var report = Load(fileSystem);

        Assert.Single(report.Packs);
        Assert.False(report.Diagnostics.HasErrors);
    }

    [Fact]
    public void WarnsAboutIncompatibleOptionalDependency()
    {
        var fileSystem = PackWith("A", Manifest("aaa.addon", dependencies: Needs("zzz.extra", "^3.0.0", optional: true)))
            .With($"{Root}/Z/ccf-pack.json", Manifest("zzz.extra", "1.0.0"));

        var report = Load(fileSystem);

        Assert.Equal(2, report.Packs.Count);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.OptionalDependencyIgnored);
    }

    [Fact]
    public void LaterPackWinsTranslationConflicts()
    {
        var fileSystem = PackWith("A", Manifest("aaa.addon", dependencies: Needs("zzz.base")), ("i18n/pt.json", """{ "Tea": "Chá gelado" }"""))
            .With($"{Root}/Z/ccf-pack.json", Manifest("zzz.base"))
            .With($"{Root}/Z/i18n/pt.json", """{ "Tea": "Chá" }""");

        var report = Load(fileSystem);

        Assert.True(report.Localization.TryTranslate("pt", "Tea", out var translated));
        Assert.Equal("Chá gelado", translated);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.TranslationConflict);
    }
}
