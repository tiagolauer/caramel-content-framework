using CaramelContentFramework.Core.SaveGuard;
using Xunit;

namespace CaramelContentFramework.Core.Tests;

public sealed class SaveGuardTests
{
    private const string Cookie = "ccf:tester.snacks/cookie";
    private const string Tea = "ccf:tester.snacks/tea";

    private sealed record Entry(string Id, int Quantity);

    private static ReconcileOutcome<Entry> Reconcile(IEnumerable<Entry> current, IEnumerable<StoredStack> parked, params string[] available) =>
        OrphanReconciler.Reconcile(current, entry => new StoredStack(entry.Id, entry.Quantity), parked, available.Contains);

    [Fact]
    public void ParksItemsWhosePackIsMissing()
    {
        var outcome = Reconcile(new[] { new Entry("wood", 5), new Entry(Cookie, 3), new Entry(Cookie, 2) }, Array.Empty<StoredStack>());

        Assert.Equal("wood", Assert.Single(outcome.Kept).Id);
        Assert.Equal(new StoredStack(Cookie, 5), Assert.Single(outcome.Parked));
        Assert.True(outcome.Changed);
    }

    [Fact]
    public void NeverTouchesVanillaItems()
    {
        var outcome = Reconcile(new[] { new Entry("unknown_vanilla_id", 1) }, Array.Empty<StoredStack>());

        Assert.Single(outcome.Kept);
        Assert.Empty(outcome.Parked);
    }

    [Fact]
    public void RestoresParkedItemsWhenThePackReturns()
    {
        var outcome = Reconcile(new[] { new Entry("wood", 1) }, new[] { new StoredStack(Cookie, 4), new StoredStack(Tea, 1) }, Cookie);

        Assert.Equal(new StoredStack(Cookie, 4), Assert.Single(outcome.Restored));
        Assert.Equal(new StoredStack(Tea, 1), Assert.Single(outcome.Parked));
    }

    [Fact]
    public void LedgerRoundTripsThroughJson()
    {
        var ledger = new OrphanLedger();
        ledger.Replace("inventory", new[] { new StoredStack(Tea, 2) }, new[] { new StoredStack(Cookie, 3) });

        var parsed = OrphanLedger.Parse(ledger.Serialize()).Value;

        Assert.Equal(new StoredStack(Tea, 2), Assert.Single(parsed.ParkedIn("inventory")));
        Assert.Equal(new StoredStack(Cookie, 3), Assert.Single(parsed.PendingIn("inventory")));
        Assert.Equal(2, parsed.Unresolved("inventory").Count);
    }

    [Fact]
    public void ConfirmingPendingKeepsParkedItems()
    {
        var ledger = new OrphanLedger();
        ledger.Replace("inventory", new[] { new StoredStack(Tea, 2) }, new[] { new StoredStack(Cookie, 3) });

        Assert.True(ledger.ConfirmPending(_ => true));
        Assert.False(ledger.ConfirmPending(_ => true));
        Assert.Empty(ledger.PendingIn("inventory"));
        Assert.Single(ledger.ParkedIn("inventory"));
    }

    [Fact]
    public void PendingItemsStayUntilTheSaveReallyHasThem()
    {
        var ledger = new OrphanLedger();
        ledger.Replace("inventory", Array.Empty<StoredStack>(), new[] { new StoredStack(Cookie, 3), new StoredStack(Tea, 1) });

        Assert.False(ledger.ConfirmPending(_ => false));
        Assert.Equal(2, ledger.PendingIn("inventory").Count);

        Assert.True(ledger.ConfirmPending(id => id == Cookie));
        Assert.Equal(new StoredStack(Tea, 1), Assert.Single(ledger.PendingIn("inventory")));
        Assert.True(ledger.HasPending);
    }

    [Fact]
    public void EmptyLedgerReportsEmpty()
    {
        var ledger = new OrphanLedger();
        ledger.Replace("inventory", Array.Empty<StoredStack>(), Array.Empty<StoredStack>());

        Assert.True(ledger.IsEmpty);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "format": 99 }""")]
    [InlineData("""{ "format": 1, "containers": { "inventory": { "parked": [ { "id": 3 } ] } } }""")]
    public void RefusesDamagedLedgers(string text)
    {
        Assert.True(OrphanLedger.Parse(text).IsFailure);
    }
}
