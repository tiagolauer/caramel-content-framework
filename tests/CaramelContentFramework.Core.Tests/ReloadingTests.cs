using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Localization;
using CaramelContentFramework.Core.Registry;
using CaramelContentFramework.Core.Reloading;
using CaramelContentFramework.Core.Versioning;
using Xunit;

namespace CaramelContentFramework.Core.Tests;

public sealed class ReloadingTests
{
    private const string Items = "C:/Game/BepInEx/plugins/Snacks/content/items.json";
    private const string Icon = "C:/Game/BepInEx/plugins/Snacks/assets/cookie.png";
    private const string PackId = "tester.snacks";

    private const string CookieId = "ccf:tester.snacks/cookie";
    private const string JarId = "ccf:tester.snacks/jar";

    private const string Jar = """
        {
          "id": "jar",
          "name": "Jar of Caramel",
          "description": "Thick and salted.",
          "icon": "assets/cookie.png",
          "shop": { "price": 25, "category": "other" }
        }
        """;

    private const string Cake = """
        {
          "id": "cake",
          "name": "Cake",
          "description": "A slice.",
          "icon": "assets/cookie.png"
        }
        """;

    private static InMemoryFileSystem Pack(params string[] items) =>
        PackFixtures.PackWith(
            "Snacks",
            PackFixtures.Manifest(PackId),
            ("content/items.json", PackFixtures.Items(string.Join(",", items))),
            ("assets/cookie.png", "png"));

    private static LoadReport Load(InMemoryFileSystem fileSystem) =>
        new PackLoader(fileSystem, SemanticVersion.Parse("0.1.0").Value, ContentFileReader.CreateDefault()).Load(PackFixtures.Root);

    private static FolderSnapshot Snapshot(params (string Path, long Ticks)[] files) =>
        new(files.ToDictionary(file => file.Path, file => new FileStamp(file.Ticks, 10)));

    private static ItemDefinition Item(string localId, int price = 10) =>
        new(new ContentId(PackId, localId), "Name", string.Empty, "icon.png", 99, ItemCategoryKind.Resources, null, new ShopComponent(price, 10, 1, ShopCategoryKind.Other));

    [Fact]
    public void SnapshotReportsChangedAddedAndRemovedFiles()
    {
        var before = Snapshot((Items, 1), (Icon, 1));
        var after = Snapshot((Items, 2), ("C:/Game/BepInEx/plugins/Snacks/i18n/pt.json", 1));

        var change = after.ChangesSince(before);

        Assert.Equal(new[] { Items, "C:/Game/BepInEx/plugins/Snacks/i18n/pt.json" }, change.ChangedFiles);
        Assert.Equal(new[] { Icon }, change.RemovedFiles);
    }

    [Fact]
    public void SnapshotIgnoresTheCaseOfPaths()
    {
        var change = Snapshot((Items.ToUpperInvariant(), 1)).ChangesSince(Snapshot((Items, 1)));

        Assert.True(change.IsEmpty);
    }

    [Fact]
    public void GateStaysClosedWhileNothingChanges()
    {
        var gate = new ReloadGate(Snapshot((Items, 1)));

        Assert.Null(gate.Observe(Snapshot((Items, 1))));
        Assert.Null(gate.Observe(Snapshot((Items, 1))));
    }

    [Fact]
    public void GateOpensOnlyWhenAChangeHasSettled()
    {
        var gate = new ReloadGate(Snapshot((Items, 1)));

        Assert.Null(gate.Observe(Snapshot((Items, 2))));
        Assert.Null(gate.Observe(Snapshot((Items, 3))));
        var change = gate.Observe(Snapshot((Items, 3)));

        Assert.NotNull(change);
        Assert.Equal(new[] { Items }, change!.ChangedFiles);
        Assert.Null(gate.Observe(Snapshot((Items, 3))));
    }

    [Fact]
    public void GateForgetsAChangeThatWasUndone()
    {
        var gate = new ReloadGate(Snapshot((Items, 1)));

        Assert.Null(gate.Observe(Snapshot((Items, 2))));
        Assert.Null(gate.Observe(Snapshot((Items, 1))));
        Assert.Null(gate.Observe(Snapshot((Items, 2))));
    }

    [Fact]
    public void PlanSeparatesAddedChangedAndMissingItems()
    {
        var registry = new ContentRegistry(new SyntheticTypeAllocator());
        foreach (var item in Load(Pack(PackFixtures.Cookie, Jar)).Items)
        {
            registry.Register(item);
        }

        registry.Register(Item("tea"));
        var packItems = new[] { CookieId, JarId, "ccf:tester.snacks/tea" };
        var edited = Load(Pack(PackFixtures.Cookie, Jar.Replace("\"price\": 25", "\"price\": 30"), Cake));

        var plan = ReloadPlanner.Plan(registry, packItems, edited);

        Assert.Equal("ccf:tester.snacks/cake", Assert.Single(plan.Added).Id.Global);
        Assert.Equal(JarId, Assert.Single(plan.Changed).Id.Global);
        Assert.Equal(new[] { "ccf:tester.snacks/tea" }, plan.Missing);
        Assert.Equal(new[] { PackId }, plan.AppliedPackIds);
        Assert.Empty(plan.HeldPackIds);
    }

    [Fact]
    public void PlanHoldsAPackThatHasErrors()
    {
        var registry = new ContentRegistry(new SyntheticTypeAllocator());
        foreach (var item in Load(Pack(PackFixtures.Cookie, Jar)).Items)
        {
            registry.Register(item);
        }

        var broken = Load(Pack(PackFixtures.Cookie, "{ \"id\": \"jar\", \"name\": "));

        var plan = ReloadPlanner.Plan(registry, new[] { CookieId, JarId }, broken);

        Assert.Empty(plan.Added);
        Assert.Empty(plan.Changed);
        Assert.Empty(plan.Missing);
        Assert.Empty(plan.AppliedPackIds);
        Assert.Equal(new[] { PackId }, plan.HeldPackIds);
    }

    [Fact]
    public void ReplacingAnItemKeepsItsTypeValueAndPlace()
    {
        var registry = new ContentRegistry(new SyntheticTypeAllocator());
        var cookie = registry.Register(Item("cookie")).Value;
        registry.Register(Item("jar"));

        var replaced = registry.Replace(Item("cookie", 99)).Value;

        Assert.Equal(cookie.TypeValue, replaced.TypeValue);
        Assert.Equal(99, replaced.Definition.Shop!.Price);
        Assert.Same(replaced, registry.Items[0]);
        Assert.True(registry.TryGet(cookie.TypeValue, out var byType));
        Assert.Same(replaced, byType);
        Assert.Equal(2, registry.Items.Count);
    }

    [Fact]
    public void ReplacingAnUnknownItemFails()
    {
        var registry = new ContentRegistry(new SyntheticTypeAllocator());

        Assert.True(registry.Replace(Item("cookie")).IsFailure);
    }

    [Fact]
    public void ReplacingTranslationsDropsOldTextsOfThePackAndKeepsTheOthers()
    {
        var location = new SourceLocation("test");
        var diagnostics = new DiagnosticBag();
        var catalog = new LocalizationCatalog();
        catalog.AddEntries(PackId, "pt", new Dictionary<string, string> { ["Cookie"] = "Biscoito", ["Jar"] = "Pote" }, diagnostics, location);
        catalog.AddEntries("other.mod", "pt", new Dictionary<string, string> { ["Tea"] = "Chá" }, diagnostics, location);
        var fresh = new LocalizationCatalog();
        fresh.AddEntries(PackId, "pt", new Dictionary<string, string> { ["Cookie"] = "Bolacha" }, diagnostics, location);
        fresh.AddEntries(PackId, "es", new Dictionary<string, string> { ["Cookie"] = "Galleta" }, diagnostics, location);

        catalog.ReplaceEntriesOf(new[] { PackId }, fresh);

        Assert.True(catalog.TryTranslate("pt", "Cookie", out var cookie));
        Assert.Equal("Bolacha", cookie);
        Assert.False(catalog.TryTranslate("pt", "Jar", out _));
        Assert.True(catalog.TryTranslate("pt", "Tea", out _));
        Assert.True(catalog.TryTranslate("es", "Cookie", out _));
    }
}
