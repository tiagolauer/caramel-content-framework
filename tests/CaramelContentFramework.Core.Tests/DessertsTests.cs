using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Packs;
using CaramelContentFramework.Core.Versioning;
using Xunit;
using static CaramelContentFramework.Core.Tests.PackFixtures;

namespace CaramelContentFramework.Core.Tests;

public sealed class DessertsTests
{
    private const string Icon = "assets/honey_cake.png";
    private const string CollidingPackA = "tester.p1079599";
    private const string CollidingPackB = "tester.p1262382";

    private static readonly SemanticVersion Framework = SemanticVersion.Parse("0.1.0").Value;

    private static LoadReport Load(InMemoryFileSystem fileSystem) =>
        new PackLoader(fileSystem, Framework, ContentFileReader.CreateDefault()).Load(Root);

    private static string Dessert(string id = "honey_cake", string form = "carrot_cake", int price = 30, int energy = 55, string extra = "") =>
        $$"""{ "id": "{{id}}", "name": "Honey Cake Slice", "form": "{{form}}", "icon": "{{Icon}}", "price": {{price}}, "energy": {{energy}}{{extra}} }""";

    private static LoadReport LoadBakery(string body) =>
        Load(PackWith("Bakery", Manifest("tester.bakery"), ("content/desserts.json", Desserts(body)), (Icon, "png")));

    private static Diagnostic SingleError(LoadReport report) =>
        Assert.Single(report.Diagnostics.All, diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

    [Fact]
    public void LoadsADessertWithEveryField()
    {
        var report = LoadBakery(Dessert(extra: """, "level": 3, "perk": { "kind": "tips", "percent": 10 }"""));

        Assert.False(report.Diagnostics.HasErrors, string.Join("\n", report.Diagnostics.All));
        var dessert = Assert.Single(report.Desserts);
        Assert.Equal("ccf:tester.bakery/honey_cake", dessert.Id.Global);
        Assert.Equal("Honey Cake Slice", dessert.Name);
        Assert.Equal("carrot_cake", dessert.FormId);
        Assert.EndsWith(Icon, dessert.IconPath);
        Assert.Equal(3, dessert.Level);
        Assert.Equal(30, dessert.Price);
        Assert.Equal(55, dessert.Energy);
        Assert.Equal(new DessertPerkComponent(DessertPerkKind.Tips, 10), dessert.Perk);
        Assert.Empty(report.Items);
    }

    [Fact]
    public void LevelAndPerkAreOptional()
    {
        var dessert = Assert.Single(LoadBakery(Dessert()).Desserts);

        Assert.Equal(DessertLimits.DefaultLevel, dessert.Level);
        Assert.Null(dessert.Perk);
    }

    [Theory]
    [InlineData("lowerDrain")]
    [InlineData("lower_drain")]
    [InlineData("LowerDrain")]
    public void ReadsThePerkKindInAnySpelling(string spelling)
    {
        var report = LoadBakery(Dessert(extra: $$""", "perk": { "kind": "{{spelling}}", "percent": 15 }"""));

        Assert.Equal(DessertPerkKind.LowerDrain, Assert.Single(report.Desserts).Perk!.Kind);
    }

    [Fact]
    public void RejectsAnUnknownFormAndSuggestsTheClosest()
    {
        var report = LoadBakery(Dessert(form: "carot_cake"));

        Assert.Empty(report.Desserts);
        var error = SingleError(report);
        Assert.Equal(DiagnosticCodes.InvalidValue, error.Code);
        Assert.Equal("$.desserts[0].form", error.Location!.JsonPath);
        Assert.Contains("did you mean 'carrot_cake'", error.Message);
    }

    [Fact]
    public void AFestiveDessertIsNotAForm()
    {
        var report = LoadBakery(Dessert(form: "gingerbread_star"));

        Assert.Empty(report.Desserts);
        Assert.Contains("regular desserts", SingleError(report).Message);
    }

    [Theory]
    [InlineData(0, 55, "$.desserts[0].price")]
    [InlineData(DessertLimits.MaxPrice + 1, 55, "$.desserts[0].price")]
    [InlineData(30, 0, "$.desserts[0].energy")]
    [InlineData(30, DessertLimits.MaxEnergy + 1, "$.desserts[0].energy")]
    public void RejectsAPriceOrEnergyOutOfRange(int price, int energy, string path)
    {
        var report = LoadBakery(Dessert(price: price, energy: energy));

        Assert.Empty(report.Desserts);
        var error = SingleError(report);
        Assert.Equal(DiagnosticCodes.InvalidValue, error.Code);
        Assert.Equal(path, error.Location!.JsonPath);
    }

    [Theory]
    [InlineData("\"level\": 0", "$.desserts[0].level")]
    [InlineData("\"level\": 9", "$.desserts[0].level")]
    [InlineData("\"perk\": { \"kind\": \"speed\", \"percent\": 0 }", "$.desserts[0].perk.percent")]
    [InlineData("\"perk\": { \"kind\": \"speed\", \"percent\": 51 }", "$.desserts[0].perk.percent")]
    public void RejectsALevelOrPerkOutOfRange(string field, string path)
    {
        var report = LoadBakery(Dessert(extra: $", {field}"));

        Assert.Empty(report.Desserts);
        var error = SingleError(report);
        Assert.Equal(DiagnosticCodes.InvalidValue, error.Code);
        Assert.Equal(path, error.Location!.JsonPath);
    }

    [Fact]
    public void FormPriceAndEnergyAreRequired()
    {
        var report = LoadBakery($$"""{ "id": "honey_cake", "name": "Honey Cake Slice", "icon": "{{Icon}}" }""");

        Assert.Empty(report.Desserts);
        var errors = report.Diagnostics.All.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.Equal(3, errors.Length);
        Assert.All(errors, error => Assert.Equal(DiagnosticCodes.MissingRequiredField, error.Code));
    }

    [Fact]
    public void APerkNeedsItsKind()
    {
        var report = LoadBakery(Dessert(extra: """, "perk": { "percent": 10 }"""));

        Assert.Empty(report.Desserts);
        var error = SingleError(report);
        Assert.Equal(DiagnosticCodes.MissingRequiredField, error.Code);
        Assert.Equal("$.desserts[0].perk", error.Location!.JsonPath);
    }

    [Fact]
    public void AnUnknownPerkNamesTheValidOnes()
    {
        var report = LoadBakery(Dessert(extra: """, "perk": { "kind": "luck", "percent": 10 }"""));

        Assert.Empty(report.Desserts);
        Assert.Contains("speed, lowerDrain, gatherLuck, tips, reputation", SingleError(report).Message);
    }

    [Fact]
    public void ReportsAMissingIcon()
    {
        var report = Load(PackWith("Bakery", Manifest("tester.bakery"), ("content/desserts.json", Desserts(Dessert()))));

        Assert.Empty(report.Desserts);
        Assert.Equal(DiagnosticCodes.AssetNotFound, SingleError(report).Code);
    }

    [Fact]
    public void SkipsOnlyTheBrokenDessert()
    {
        var report = LoadBakery($"{Dessert()}, {Dessert(id: "plum_tart", form: "plum_tart")}");

        Assert.Equal("honey_cake", Assert.Single(report.Desserts).Id.LocalId);
        Assert.Equal("$.desserts[1].form", SingleError(report).Location!.JsonPath);
    }

    [Fact]
    public void AnItemAndADessertCannotShareAnId()
    {
        var item = $$"""{ "id": "honey_cake", "name": "Honey Cake Box", "icon": "{{Icon}}" }""";
        var fileSystem = PackWith(
            "Bakery",
            Manifest("tester.bakery"),
            ("content/a-items.json", Items(item)),
            ("content/b-desserts.json", Desserts(Dessert())),
            (Icon, "png"));

        var report = Load(fileSystem);

        Assert.Single(report.Items);
        Assert.Empty(report.Desserts);
        Assert.Equal(DiagnosticCodes.DuplicateContentId, SingleError(report).Code);
    }

    [Fact]
    public void ItemsAndDessertsCanShareAFile()
    {
        var content = $$"""{ "items": [ {{Cookie}} ], "desserts": [ {{Dessert()}} ] }""";
        var fileSystem = PackWith(
            "Bakery",
            Manifest("tester.bakery"),
            ("content/all.json", content),
            ("assets/cookie.png", "png"),
            (Icon, "png"));

        var report = Load(fileSystem);

        Assert.False(report.Diagnostics.HasErrors, string.Join("\n", report.Diagnostics.All));
        Assert.Single(report.Items);
        Assert.Single(report.Desserts);
    }

    [Fact]
    public void ThePackSummaryCountsDesserts()
    {
        var report = LoadBakery(Dessert());

        var summary = Assert.Single(report.Diagnostics.All, diagnostic => diagnostic.Code == DiagnosticCodes.PackLoaded);
        Assert.Contains("0 item(s), 1 dessert(s)", summary.Message);
    }

    [Fact]
    public void TheKindIdIsStableAndReadable()
    {
        var dessert = Assert.Single(LoadBakery(Dessert()).Desserts);

        Assert.Equal("ccf_21f813b1_honey_cake", dessert.KindId);
        Assert.True(DessertKindId.IsValid(dessert.KindId));
    }

    [Fact]
    public void TheSameIdInTwoPacksGetsTwoKindIds()
    {
        var first = DessertKindId.For(new ContentId("tester.bakery", "honey_cake"));
        var second = DessertKindId.For(new ContentId("other.bakery", "honey_cake"));

        Assert.Equal("ccf_bf785e6a_honey_cake", second);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void TheLongestIdStillMakesAValidKindId()
    {
        var localId = new string('a', PackRules.MaxLocalIdLength);

        Assert.True(DessertKindId.IsValid(DessertKindId.For(new ContentId("tester.bakery", localId))));
    }

    [Theory]
    [InlineData("butter_cookie")]
    [InlineData("own_3")]
    [InlineData("ccf_21f813b1_honey|cake")]
    [InlineData("ccf_21F813B1_honey_cake")]
    [InlineData("ccf_21f813b1_")]
    [InlineData(null)]
    public void OnlyFrameworkKindIdsAreValid(string? kindId)
    {
        Assert.False(DessertKindId.IsValid(kindId));
    }

    [Fact]
    public void ASecondDessertOnTheSameKindIdIsALoadError()
    {
        var fileSystem = PackWith("First", Manifest(CollidingPackA), ("content/desserts.json", Desserts(Dessert(id: "cake"))), (Icon, "png"))
            .With($"{Root}/Second/ccf-pack.json", Manifest(CollidingPackB))
            .With($"{Root}/Second/content/desserts.json", Desserts(Dessert(id: "cake")))
            .With($"{Root}/Second/{Icon}", "png");

        var report = Load(fileSystem);

        Assert.Equal(
            DessertKindId.For(new ContentId(CollidingPackA, "cake")),
            DessertKindId.For(new ContentId(CollidingPackB, "cake")));
        Assert.Equal(2, report.Packs.Count);
        Assert.Single(report.Desserts);
        Assert.Equal(DiagnosticCodes.KindIdCollision, SingleError(report).Code);
    }

    [Fact]
    public void KnowsTheSixteenRegularForms()
    {
        Assert.Equal(16, DessertForms.All.Count);
        Assert.Equal(16, DessertForms.Ids.Distinct().Count());
        Assert.All(DessertForms.Ids, id => Assert.Matches(PackRules.LocalIdPattern, id));
        Assert.True(DessertForms.TryGet("creek_cake", out var form));
        Assert.Equal(new DessertForm("creek_cake", DessertEatStyle.Fork, 6), form);
        Assert.False(DessertForms.TryGet("gingerbread_star", out _));
    }
}
