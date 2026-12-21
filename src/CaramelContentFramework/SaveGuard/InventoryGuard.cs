using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Registry;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Core.SaveGuard;
using CaramelContentFramework.Infrastructure;

namespace CaramelContentFramework.SaveGuard;

public sealed class InventoryGuard
{
    public const string Container = "inventory";
    private const int AnySlot = -1;

    private readonly ContentRegistry registry;
    private readonly SaveLedgerStore store;
    private readonly IFrameworkLog log;
    private string? activeSlotFile;
    private OrphanLedger? activeLedger;
    private bool commitStarted;

    public InventoryGuard(ContentRegistry registry, SaveLedgerStore store, IFrameworkLog log)
    {
        this.registry = registry;
        this.store = store;
        this.log = log;
    }

    public void BeforeInventoryLoad(InventorySaveData? data)
    {
        if (data is null || !GamePrefs.UsesFile(GamePrefs.Slot))
        {
            return;
        }

        var slotFile = GamePrefs.FileOf(GamePrefs.Slot);
        var sameSession = slotFile == activeSlotFile && activeLedger is not null;
        var loaded = sameSession ? Result<OrphanLedger>.Ok(activeLedger!) : store.Load(slotFile);
        if (loaded.IsFailure)
        {
            log.Error($"Save guard is off for this save: {loaded.Error}. Items from missing packs will not be kept this session.");
            activeSlotFile = null;
            activeLedger = null;
            return;
        }

        var ledger = loaded.Value;
        var stillPending = sameSession ? ledger.PendingIn(Container) : Array.Empty<StoredStack>();
        var candidates = sameSession ? ledger.ParkedIn(Container) : ledger.Unresolved(Container);
        var outcome = OrphanReconciler.Reconcile(
            data.items ?? new List<InventorySaveEntry>(),
            entry => entry is null || string.IsNullOrEmpty(entry.id) ? null : new StoredStack(entry.id, entry.quantity),
            candidates,
            registry.Contains);

        var parkedBasket = ParkBasketIfOrphaned(data);
        var items = outcome.Kept.ToList();
        items.AddRange(outcome.Restored.Select(stack => new InventorySaveEntry { id = stack.ItemId, quantity = stack.Quantity, slotIndex = AnySlot }));
        data.items = items;

        ledger.Replace(Container, outcome.Parked.Concat(parkedBasket), outcome.Restored.Concat(stillPending));
        activeSlotFile = slotFile;
        activeLedger = ledger;
        Persist();
        Report(outcome.NewlyParked.Concat(parkedBasket), outcome.Restored);
    }

    public void BeforeCommit()
    {
        if (activeLedger is not null && activeLedger.HasPending)
        {
            commitStarted = true;
        }
    }

    public void AfterSlotWritten(int slot, bool written)
    {
        if (!written || !commitStarted || activeLedger is null || activeSlotFile != GamePrefs.FileOf(slot))
        {
            return;
        }

        commitStarted = false;
        if (activeLedger.ConfirmPending())
        {
            Persist();
        }
    }

    public void SlotWiped(int slot)
    {
        var slotFile = GamePrefs.FileOf(slot);
        if (slotFile == activeSlotFile)
        {
            activeSlotFile = null;
            activeLedger = null;
            commitStarted = false;
        }

        var deleted = store.Delete(slotFile);
        if (deleted.IsFailure)
        {
            log.Warning($"Save guard file of slot {slot} was not removed: {deleted.Error}");
        }
    }

    private IReadOnlyList<StoredStack> ParkBasketIfOrphaned(InventorySaveData data)
    {
        if (!ContentId.IsFrameworkId(data.basketId) || registry.Contains(data.basketId))
        {
            return Array.Empty<StoredStack>();
        }

        var parked = data.basketQuantity > 0
            ? new[] { new StoredStack(data.basketId, data.basketQuantity) }
            : Array.Empty<StoredStack>();
        data.basketId = string.Empty;
        data.basketQuantity = 0;
        return parked;
    }

    private void Persist()
    {
        var saved = store.Save(activeSlotFile!, activeLedger!);
        if (saved.IsFailure)
        {
            log.Error($"Save guard could not write its file: {saved.Error}");
        }
    }

    private void Report(IEnumerable<StoredStack> parked, IEnumerable<StoredStack> restored)
    {
        foreach (var stack in parked)
        {
            log.Warning($"Save guard kept {stack.Quantity} x {stack.ItemId} aside: its pack is not installed. Reinstall it and the items come back.");
        }

        foreach (var stack in restored)
        {
            log.Info($"Save guard returned {stack.Quantity} x {stack.ItemId} to the inventory.");
        }
    }
}
