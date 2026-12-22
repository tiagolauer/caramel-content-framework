using System.Text;
using CaramelContentFramework.Core.Authoring;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Packs;
using CaramelContentFramework.Core.Versioning;
using Xunit;

namespace CaramelContentFramework.Core.Tests;

public sealed class PackScaffoldTests
{
    private const int PngWidthOffset = 16;
    private const int PngHeightOffset = 20;
    private const int IconSize = 32;

    private static readonly SemanticVersion Framework = new(0, 1, 3);
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    private static PackScaffoldPlan Plan(string packId, string? name = null, string? author = null) =>
        PackScaffold.Create(new ScaffoldRequest(packId, name, author, Framework)).Value;

    private static string TextOf(PackScaffoldPlan plan, string relativePath) =>
        Encoding.UTF8.GetString(plan.Files.Single(file => file.RelativePath == relativePath).Content);

    [Fact]
    public void GeneratedPackLoadsWithoutErrorsOrWarnings()
    {
        var plan = Plan("kiry.cozy-drinks");
        var fileSystem = new InMemoryFileSystem();
        foreach (var file in plan.Files)
        {
            fileSystem.With($"{PackFixtures.Root}/{plan.FolderName}/{file.RelativePath}", Encoding.UTF8.GetString(file.Content));
        }

        var report = new PackLoader(fileSystem, Framework, ContentFileReader.CreateDefault()).Load(PackFixtures.Root);

        Assert.Empty(report.Rejected);
        Assert.Equal(0, report.Diagnostics.ErrorCount);
        Assert.Equal(0, report.Diagnostics.WarningCount);
        var item = Assert.Single(report.Items);
        Assert.Equal($"ccf:kiry.cozy-drinks/{PackScaffold.SampleItemId}", item.Id.Global);
        Assert.NotNull(item.Food);
        Assert.NotNull(item.Shop);
        Assert.True(report.Localization.TryTranslate("pt", PackScaffold.SampleItemName, out var translated));
        Assert.Equal("Bala de Caramelo", translated);
    }

    [Fact]
    public void DerivesNameFolderAndAuthorFromTheId()
    {
        var plan = Plan("kiry.cozy-drinks");

        Assert.Equal("Cozy Drinks", plan.PackName);
        Assert.Equal("CozyDrinks", plan.FolderName);
        Assert.Equal("kiry", plan.Author);
    }

    [Fact]
    public void UsesTheGivenNameAndAuthor()
    {
        var plan = Plan("kiry.teatime", "Tea & \"Cakes\"", "Kiry B.");

        Assert.Equal("TeaCakes", plan.FolderName);
        var manifest = TextOf(plan, PackRules.ManifestFileName);
        Assert.Contains("\"name\": \"Tea & \\\"Cakes\\\"\"", manifest);
        Assert.Contains("\"author\": \"Kiry B.\"", manifest);
    }

    [Fact]
    public void AsksForTheMinorLineOfTheFramework()
    {
        var manifest = TextOf(Plan("kiry.teatime"), PackRules.ManifestFileName);

        Assert.Contains("\"framework\": \"^0.1.0\"", manifest);
    }

    [Theory]
    [InlineData("Cozy Drinks")]
    [InlineData("cozydrinks")]
    [InlineData("")]
    public void RejectsAnIdThatIsNotAuthorDotPack(string packId)
    {
        var result = PackScaffold.Create(new ScaffoldRequest(packId, null, null, Framework));

        Assert.True(result.IsFailure);
        Assert.Contains("not a valid pack id", result.Error);
    }

    [Fact]
    public void RejectsANameThatCannotNameAFolder()
    {
        var result = PackScaffold.Create(new ScaffoldRequest("kiry.teatime", "!!!", null, Framework));

        Assert.True(result.IsFailure);
        Assert.Contains("no letters or digits", result.Error);
    }

    [Fact]
    public void ShipsASquarePngIcon()
    {
        var icon = Plan("kiry.teatime").Files.Single(file => file.RelativePath == PackScaffold.SampleIconFile).Content;

        Assert.Equal(PngSignature, icon.Take(PngSignature.Length).ToArray());
        Assert.Equal(IconSize, BigEndian(icon, PngWidthOffset));
        Assert.Equal(IconSize, BigEndian(icon, PngHeightOffset));
    }

    private static int BigEndian(byte[] bytes, int offset) =>
        (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
}
