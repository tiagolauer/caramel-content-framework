using CaramelContentFramework.Core.SaveGuard;
using Xunit;

namespace CaramelContentFramework.Core.Tests;

public sealed class StorageGuardTests
{
    private const string Cookie = "ccf:tester.snacks/cookie";
    private const string Jar = "ccf:tester.snacks/jar";
    private const string Installed = "ccf:tester.other/tea";

    private static bool IsHidden(string id) => id is Cookie or Jar;

    [Fact]
    public void PutsMissingPackItemsBackInTheirSlot()
    {
        var outcome = HiddenEntryKeeper.Keep(
            new[] { "0|wood|5", "3|" + Cookie + "|4" },
            new[] { "0|wood|4" },
            IsHidden);

        Assert.Equal(new[] { "0|wood|4", "3|" + Cookie + "|4" }, outcome.Entries);
        Assert.Equal(new StoredStack(Cookie, 4), Assert.Single(outcome.Kept));
        Assert.Empty(outcome.Displaced);
        Assert.True(outcome.Changed);
    }

    [Fact]
    public void MovesItemsOutWhenTheirSlotWasTaken()
    {
        var outcome = HiddenEntryKeeper.Keep(
            new[] { "3|" + Cookie + "|4" },
            new[] { "3|wood|1" },
            IsHidden);

        Assert.Equal(new[] { "3|wood|1" }, outcome.Entries);
        Assert.Empty(outcome.Kept);
        Assert.Equal(new StoredStack(Cookie, 4), Assert.Single(outcome.Displaced));
    }

    [Fact]
    public void LeavesGameItemsAndInstalledPackItemsToTheGame()
    {
        var outcome = HiddenEntryKeeper.Keep(
            new[] { "0|wood|5", "1|unknown_game_item|2", "2|" + Installed + "|1" },
            Array.Empty<string>(),
            IsHidden);

        Assert.Empty(outcome.Entries);
        Assert.False(outcome.Changed);
    }

    [Fact]
    public void OnlyOneItemCanComeBackToASlot()
    {
        var outcome = HiddenEntryKeeper.Keep(
            new[] { "2|" + Cookie + "|1", "2|" + Jar + "|3" },
            Array.Empty<string>(),
            IsHidden);

        Assert.Equal(new[] { "2|" + Cookie + "|1" }, outcome.Entries);
        Assert.Equal(new StoredStack(Jar, 3), Assert.Single(outcome.Displaced));
    }

    [Fact]
    public void NothingChangesWhenNoPackIsMissing()
    {
        var outcome = HiddenEntryKeeper.Keep(new[] { "0|wood|5" }, new[] { "0|wood|5" }, IsHidden);

        Assert.False(outcome.Changed);
        Assert.Equal(new[] { "0|wood|5" }, outcome.Entries);
    }

    [Fact]
    public void ListsHiddenItemsOfARemovedStorage()
    {
        var hidden = HiddenEntryKeeper.HiddenIn(
            new[] { "0|" + Cookie + "|2", "1|wood|9", "4|" + Cookie + "|3", "bad entry" },
            IsHidden);

        Assert.Equal(new StoredStack(Cookie, 5), Assert.Single(hidden));
    }

    [Theory]
    [InlineData("")]
    [InlineData("3|cookie")]
    [InlineData("x|cookie|1")]
    [InlineData("-1|cookie|1")]
    [InlineData("1||1")]
    [InlineData("1|cookie|0")]
    public void RejectsMalformedEntries(string entry)
    {
        Assert.Null(StorageSlot.TryParse(entry));
    }

    [Fact]
    public void ReadsAGameEntry()
    {
        Assert.Equal(new StorageSlot(7, Cookie, 12), StorageSlot.TryParse("7|" + Cookie + "|12"));
    }

    [Fact]
    public void ReconcilerSeparatesItemsAlreadyInTheLedger()
    {
        var outcome = OrphanReconciler.Reconcile(
            new[] { new StoredStack(Jar, 2) },
            stack => stack,
            new[] { new StoredStack(Cookie, 4) },
            _ => false);

        Assert.Equal(new StoredStack(Cookie, 4), Assert.Single(outcome.StillParked));
        Assert.Equal(new StoredStack(Jar, 2), Assert.Single(outcome.NewlyParked));
        Assert.Equal(2, outcome.Parked.Count);
    }
}
