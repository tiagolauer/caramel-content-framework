using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Json;
using CaramelContentFramework.Core.SaveGuard;
using Xunit;

namespace CaramelContentFramework.Core.Tests;

public sealed class DessertLedgerTests
{
    private const string HoneyCakeKind = "ccf_21f813b1_honey_cake";
    private const string PlumTartKind = "ccf_0badf00d_plum_tart";
    private const string Tea = "ccf:tester.snacks/tea";

    private static readonly DessertRecord HoneyCake = new(
        HoneyCakeKind,
        "tester.bakery",
        "Honey Cake Slice",
        "carrot_cake",
        2,
        30,
        55,
        new DessertPerkComponent(DessertPerkKind.LowerDrain, 10));

    private static readonly DessertRecord PlumTart = new(PlumTartKind, "tester.orchard", "Plum Tart", "lemon_tart", 1, 34, 50, null);

    private static OrphanLedger LedgerWith(params DessertRecord[] records)
    {
        var ledger = new OrphanLedger();
        ledger.RememberDesserts(records);
        return ledger;
    }

    [Fact]
    public void ARecordCopiesTheDefinition()
    {
        var definition = new DessertDefinition(
            new ContentId("tester.bakery", "honey_cake"),
            "Honey Cake Slice",
            "carrot_cake",
            "C:/Game/BepInEx/plugins/Bakery/assets/honey_cake.png",
            2,
            30,
            55,
            new DessertPerkComponent(DessertPerkKind.LowerDrain, 10));

        Assert.Equal(HoneyCake, DessertRecord.From(definition));
    }

    [Fact]
    public void RecordsRoundTripThroughJson()
    {
        var parsed = OrphanLedger.Parse(LedgerWith(HoneyCake, PlumTart).Serialize());

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Equal(new[] { PlumTart, HoneyCake }, parsed.Value.Desserts);
    }

    [Fact]
    public void FindsARecordByItsKindId()
    {
        var ledger = LedgerWith(HoneyCake);

        Assert.True(ledger.TryGetDessert(HoneyCakeKind, out var record));
        Assert.Equal(HoneyCake, record);
        Assert.False(ledger.TryGetDessert(PlumTartKind, out _));
    }

    [Theory]
    [InlineData(HoneyCakeKind, "Honey Cake")]
    [InlineData("ccf_0badf00d_plum__tart_2", "Plum Tart 2")]
    [InlineData("ccf_0badf00d_7up", "7up")]
    public void ALostRecordIsRebuiltFromTheKindId(string kindId, string name)
    {
        Assert.True(DessertRecord.TryRebuild(kindId, out var record));
        Assert.Equal(kindId, record.KindId);
        Assert.Equal(name, record.Name);
        Assert.Equal(DessertRecord.UnknownPack, record.PackId);
        Assert.True(DessertForms.TryGet(record.FormId, out _));
        Assert.Null(record.Perk);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("butter_cookie")]
    [InlineData("own_3")]
    [InlineData("ccf_")]
    [InlineData("ccf_0badf00d_")]
    [InlineData("ccf_nothexx0_tart")]
    public void OnlyFrameworkKindIdsAreRebuilt(string? kindId)
    {
        Assert.False(DessertRecord.TryRebuild(kindId, out _));
    }

    [Fact]
    public void WritesThePerkTheWayPacksSpellIt()
    {
        Assert.Contains("\"lowerDrain\"", LedgerWith(HoneyCake).Serialize());
    }

    [Fact]
    public void RecordsStayWhenTheirPackIsGone()
    {
        var ledger = LedgerWith(HoneyCake, PlumTart);

        Assert.False(ledger.RememberDesserts(new[] { PlumTart }));

        Assert.Equal(2, ledger.Desserts.Count);
        Assert.Equal(HoneyCake, Assert.Single(ledger.OrphanDesserts(kindId => kindId == PlumTartKind)));
    }

    [Fact]
    public void AReturningPackReplacesItsRecord()
    {
        var ledger = LedgerWith(HoneyCake);
        var repriced = HoneyCake with { Price = 40 };

        Assert.True(ledger.RememberDesserts(new[] { repriced }));
        Assert.False(ledger.RememberDesserts(new[] { repriced }));

        Assert.Equal(40, Assert.Single(ledger.Desserts).Price);
        Assert.Empty(ledger.OrphanDesserts(kindId => kindId == HoneyCakeKind));
    }

    [Fact]
    public void ALedgerWithOnlyDessertsIsNotEmpty()
    {
        Assert.True(new OrphanLedger().IsEmpty);
        Assert.False(LedgerWith(PlumTart).IsEmpty);
    }

    [Fact]
    public void ALedgerWithoutDessertsIsWrittenAsBefore()
    {
        var ledger = new OrphanLedger();
        ledger.Replace("inventory", new[] { new StoredStack(Tea, 2) }, Array.Empty<StoredStack>());

        Assert.DoesNotContain("desserts", ledger.Serialize());
    }

    [Theory]
    [InlineData("""{ "format": 1 }""")]
    [InlineData("""{ "format": 1, "containers": { "inventory": { "parked": [ { "id": "ccf:tester.snacks/tea", "quantity": 2 } ] } } }""")]
    public void LedgersFromBeforeDessertsStillParse(string text)
    {
        var parsed = OrphanLedger.Parse(text);

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Empty(parsed.Value.Desserts);
    }

    [Fact]
    public void DessertsAndParkedItemsLiveInTheSameFile()
    {
        var ledger = LedgerWith(HoneyCake);
        ledger.Replace("inventory", new[] { new StoredStack(Tea, 2) }, Array.Empty<StoredStack>());

        var parsed = OrphanLedger.Parse(ledger.Serialize()).Value;

        Assert.Equal(HoneyCake, Assert.Single(parsed.Desserts));
        Assert.Equal(new StoredStack(Tea, 2), Assert.Single(parsed.ParkedIn("inventory")));
    }

    [Fact]
    public void ReadsDessertsFromAFileWithoutContainers()
    {
        var text = """{ "format": 1, "desserts": [ { "kind": "ccf_0badf00d_plum_tart", "pack": "tester.orchard", "name": "Plum Tart", "form": "lemon_tart", "level": 1, "price": 34, "energy": 50 } ] }""";

        var parsed = OrphanLedger.Parse(text);

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Equal(PlumTart, Assert.Single(parsed.Value.Desserts));
    }

    [Fact]
    public void DessertsThatAreNotAListDoNotCostTheParkedItems()
    {
        var parsed = OrphanLedger.Parse("""{ "format": 1, "containers": { "inventory": { "parked": [ { "id": "ccf:tester.snacks/tea", "quantity": 2 } ] } }, "desserts": {} }""");

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Single(parsed.Value.UnreadableDesserts);
        Assert.Equal(new StoredStack(Tea, 2), Assert.Single(parsed.Value.ParkedIn("inventory")));
    }

    [Theory]
    [InlineData("""3""")]
    [InlineData("""{ "kind": "ccf_0badf00d_plum_tart", "pack": "tester.orchard", "name": "Plum Tart", "level": 1, "price": 34, "energy": 50 }""")]
    [InlineData("""{ "kind": "ccf_0badf00d_plum|tart", "pack": "tester.orchard", "name": "Plum Tart", "form": "lemon_tart", "level": 1, "price": 34, "energy": 50 }""")]
    [InlineData("""{ "kind": "plum_tart", "pack": "tester.orchard", "name": "Plum Tart", "form": "lemon_tart", "level": 1, "price": 34, "energy": 50 }""")]
    [InlineData("""{ "kind": "ccf_0badf00d_plum_tart", "pack": "tester.orchard", "name": "Plum Tart", "form": "lemon:tart", "level": 1, "price": 34, "energy": 50 }""")]
    [InlineData("""{ "kind": "ccf_0badf00d_plum_tart", "pack": "tester.orchard", "name": "Plum Tart", "form": "lemon_tart", "level": 0, "price": 34, "energy": 50 }""")]
    [InlineData("""{ "kind": "ccf_0badf00d_plum_tart", "pack": "tester.orchard", "name": "Plum Tart", "form": "lemon_tart", "level": 1, "price": 34.5, "energy": 50 }""")]
    [InlineData("""{ "kind": "ccf_0badf00d_plum_tart", "pack": "tester.orchard", "name": "Plum Tart", "form": "lemon_tart", "level": 1, "price": 34, "energy": 50, "perk": "tips" }""")]
    [InlineData("""{ "kind": "ccf_0badf00d_plum_tart", "pack": "tester.orchard", "name": "Plum Tart", "form": "lemon_tart", "level": 1, "price": 34, "energy": 50, "perk": { "kind": "luck", "percent": 10 } }""")]
    [InlineData("""{ "kind": "ccf_0badf00d_plum_tart", "pack": "tester.orchard", "name": "Plum Tart", "form": "lemon_tart", "level": 1, "price": 34, "energy": 50, "perk": { "kind": "2", "percent": 10 } }""")]
    public void ADamagedDessertRecordCostsOnlyItself(string entry)
    {
        var good = DessertRecordJson.Write(HoneyCake);
        var parsed = OrphanLedger.Parse($$"""{ "format": 1, "containers": { "inventory": { "parked": [ { "id": "ccf:tester.snacks/tea", "quantity": 2 } ] } }, "desserts": [ {{entry}}, {{JsonWriter.Write(good)}} ] }""");

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Single(parsed.Value.UnreadableDesserts);
        Assert.Equal(HoneyCake, Assert.Single(parsed.Value.Desserts));
        Assert.Equal(new StoredStack(Tea, 2), Assert.Single(parsed.Value.ParkedIn("inventory")));
    }
}
