using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Versioning;
using Xunit;
using static CaramelContentFramework.Core.Tests.PackFixtures;

namespace CaramelContentFramework.Core.Tests;

public sealed class PackLoaderTests
{
    private static readonly SemanticVersion Framework = SemanticVersion.Parse("0.1.0").Value;

    private static LoadReport Load(InMemoryFileSystem fileSystem) =>
        new PackLoader(fileSystem, Framework, ContentFileReader.CreateDefault()).Load(Root);

    [Fact]
    public void LoadsItemWithFoodAndShop()
    {
        var fileSystem = PackWith(
            "Snacks",
            Manifest("tester.snacks"),
            ("content/items.json", Items(Cookie)),
            ("assets/cookie.png", "png"));

        var report = Load(fileSystem);

        Assert.False(report.Diagnostics.HasErrors, string.Join("\n", report.Diagnostics.All));
        var item = Assert.Single(report.Items);
        Assert.Equal("ccf:tester.snacks/cookie", item.Id.Global);
        Assert.Equal(30, item.Food!.Energy);
        Assert.Equal(12, item.Shop!.Price);
        Assert.Equal(ShopCategoryKind.Baking, item.Shop.Category);
        Assert.Equal(ItemLimits.DefaultDailyStock, item.Shop.DailyStock);
    }

    [Theory]
    [InlineData("newYear")]
    [InlineData("new_year")]
    [InlineData("NewYear")]
    public void ReadsTheNewYearShopCategory(string spelling)
    {
        var fileSystem = PackWith(
            "Snacks",
            Manifest("tester.snacks"),
            ("content/items.json", Items(Cookie.Replace("\"baking\"", $"\"{spelling}\""))),
            ("assets/cookie.png", "png"));

        var report = Load(fileSystem);

        Assert.False(report.Diagnostics.HasErrors, string.Join("\n", report.Diagnostics.All));
        Assert.Equal(ShopCategoryKind.NewYear, Assert.Single(report.Items).Shop!.Category);
    }

    [Fact]
    public void RejectsAnUnknownShopCategoryAndNamesTheValidOnes()
    {
        var fileSystem = PackWith(
            "Snacks",
            Manifest("tester.snacks"),
            ("content/items.json", Items(Cookie.Replace("\"baking\"", "\"christmas\""))),
            ("assets/cookie.png", "png"));

        var report = Load(fileSystem);

        var error = Assert.Single(report.Diagnostics.All, diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        Assert.Contains("newYear", error.Message);
    }

    [Fact]
    public void SkipsOnlyTheBrokenItem()
    {
        var broken = """{ "id": "Bad Id", "name": "x", "icon": "assets/cookie.png" }""";
        var fileSystem = PackWith(
            "Snacks",
            Manifest("tester.snacks"),
            ("content/items.json", Items($"{Cookie}, {broken}")),
            ("assets/cookie.png", "png"));

        var report = Load(fileSystem);

        Assert.Single(report.Items);
        var error = Assert.Single(report.Diagnostics.All, diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        Assert.Equal(DiagnosticCodes.InvalidValue, error.Code);
        Assert.Equal("$.items[1].id", error.Location!.JsonPath);
    }

    [Fact]
    public void ReportsMissingIcon()
    {
        var fileSystem = PackWith("Snacks", Manifest("tester.snacks"), ("content/items.json", Items(Cookie)));

        var report = Load(fileSystem);

        Assert.Empty(report.Items);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.AssetNotFound);
    }

    [Fact]
    public void RefusesPathsOutsideThePack()
    {
        var item = """{ "id": "cookie", "name": "x", "icon": "../Other/cookie.png" }""";
        var fileSystem = PackWith("Snacks", Manifest("tester.snacks"), ("content/items.json", Items(item)))
            .With($"{Root}/Other/cookie.png", "png");

        var report = Load(fileSystem);

        Assert.Empty(report.Items);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Message.Contains("cannot leave the pack folder"));
    }

    [Fact]
    public void SuggestsTheFieldForATypo()
    {
        var item = """{ "id": "cookie", "name": "x", "icon": "assets/cookie.png", "maxStak": 5 }""";
        var fileSystem = PackWith("Snacks", Manifest("tester.snacks"), ("content/items.json", Items(item)), ("assets/cookie.png", "png"));

        var report = Load(fileSystem);

        Assert.Single(report.Items);
        var warning = Assert.Single(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.UnknownField);
        Assert.Contains("did you mean 'maxStack'", warning.Message);
    }

    [Fact]
    public void RejectsDuplicateItemIdsInAPack()
    {
        var fileSystem = PackWith("Snacks", Manifest("tester.snacks"), ("content/items.json", Items($"{Cookie}, {Cookie}")), ("assets/cookie.png", "png"));

        var report = Load(fileSystem);

        Assert.Single(report.Items);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.DuplicateContentId);
    }

    [Fact]
    public void RejectsPackInstalledTwice()
    {
        var fileSystem = PackWith("A", Manifest("tester.snacks"))
            .With($"{Root}/B/ccf-pack.json", Manifest("tester.snacks"));

        var report = Load(fileSystem);

        Assert.Empty(report.Packs);
        Assert.Equal(2, report.Rejected.Count);
    }

    [Fact]
    public void RejectsPackForNewerFramework()
    {
        var fileSystem = PackWith("A", Manifest("tester.future", extra: ",\n  \"framework\": \">=2.0.0\""));

        var report = Load(fileSystem);

        Assert.Empty(report.Packs);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.FrameworkVersionMismatch);
    }

    [Fact]
    public void RejectsNewerManifestFormat()
    {
        var fileSystem = new InMemoryFileSystem().With($"{Root}/A/ccf-pack.json", """{ "format": 2, "id": "tester.next", "name": "x", "version": "1.0", "author": "y" }""");

        var report = Load(fileSystem);

        Assert.Empty(report.Packs);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.UnsupportedFormat);
    }

    [Fact]
    public void ReportsInvalidManifestFields()
    {
        var fileSystem = new InMemoryFileSystem().With($"{Root}/A/ccf-pack.json", """{ "format": 1, "id": "NoDots", "name": "x", "version": "1.0", "author": "y" }""");

        var report = Load(fileSystem);

        Assert.Empty(report.Packs);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Location?.JsonPath == "$.id");
    }

    [Fact]
    public void LoadsTranslationsAndLanguages()
    {
        var fileSystem = PackWith(
            "Snacks",
            Manifest("tester.snacks", extra: ",\n  \"languages\": [ { \"code\": \"pl\", \"name\": \"Polski\" } ]"),
            ("i18n/pt.json", """{ "Matcha Cookie": "Biscoito de Matcha" }"""),
            ("i18n/Bad_Name.json", "{}"));

        var report = Load(fileSystem);

        Assert.True(report.Localization.TryTranslate("pt", "Matcha Cookie", out var translated));
        Assert.Equal("Biscoito de Matcha", translated);
        Assert.Equal("pl", Assert.Single(report.Localization.AddedLanguages).Code);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.InvalidLanguageCode);
    }

    [Fact]
    public void ReadsOnlyListedContentFiles()
    {
        var fileSystem = PackWith(
            "Snacks",
            Manifest("tester.snacks", extra: ",\n  \"content\": [ \"data/main.json\" ]"),
            ("data/main.json", Items(Cookie)),
            ("content/ignored.json", "not json"),
            ("assets/cookie.png", "png"));

        var report = Load(fileSystem);

        Assert.Single(report.Items);
        Assert.False(report.Diagnostics.HasErrors);
    }

    [Fact]
    public void WarnsAboutUnknownSections()
    {
        var fileSystem = PackWith("Snacks", Manifest("tester.snacks"), ("content/x.json", """{ "itens": [] }"""));

        var report = Load(fileSystem);

        var warning = Assert.Single(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.UnknownSection);
        Assert.Contains("did you mean 'items'", warning.Message);
    }

    [Fact]
    public void ReportsNoPacksWhenFolderIsEmpty()
    {
        var report = Load(new InMemoryFileSystem().With($"{Root}/Other/readme.txt", "x"));

        Assert.Empty(report.Packs);
        Assert.Contains(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.NoPacksFound);
    }
}
