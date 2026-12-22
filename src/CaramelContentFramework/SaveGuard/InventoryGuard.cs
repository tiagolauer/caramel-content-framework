using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Registry;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Core.SaveGuard;
using CaramelContentFramework.Infrastructure;
using UnityEngine;

namespace CaramelContentFramework.SaveGuard;

public sealed class InventoryGuard
{
    public const string Container = "inventory";
    private const string InventoryKey = "Inventory";
    private const int AnySlot = -1;

    private readonly ContentRegistry registry;
    private readonly SaveLedgerStore store;
    private readonly IFrameworkLog log;
    private readonly List<StoredStack> awaitingFromInventory = new();
    private readonly List<StoredStack> awaitingFromStorage = new();
    private string? activeSlotFile;
    private OrphanLedger? activeLedger;
    private string? peekedSlotFile;
    private OrphanLedger? peekedLedger;
    private bool commitStarted;
    private bool flushRequested;

    public InventoryGuard(ContentRegistry registry, SaveLedgerStore store, IFrameworkLog log)
    {
        this.registry = registry;
        this.store = store;
        this.log = log;
    }

    public void BeforeInventoryLoad(InventorySaveData? data)
    {
        awaitingFromInventory.Clear();
        awaitingFromStorage.Clear();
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
        if (!sameSession)
        {
            ReportUnreadable(ledger);
        }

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

        ledger.Replace(Container, outcome.StillParked, outcome.Restored.Concat(stillPending));
        awaitingFromInventory.AddRange(outcome.NewlyParked.Concat(parkedBasket));
        activeSlotFile = slotFile;
        activeLedger = ledger;
        ForgetPeekedLedger();
        flushRequested |= outcome.Restored.Count > 0 || awaitingFromInventory.Count > 0;
        Persist();
        Report(outcome.NewlyParked.Concat(parkedBasket), outcome.Restored);
    }

    public void HoldUntilCommit(IReadOnlyList<StoredStack> stacks, string origin)
    {
        if (stacks.Count == 0)
        {
            return;
        }

        if (activeLedger is null || activeSlotFile is null || activeSlotFile != CurrentSlotFile())
        {
            foreach (var stack in stacks)
            {
                log.Error($"Save guard is off for this save: {stack.Quantity} x {stack.ItemId} taken out of the {origin} will be lost when the game saves.");
            }

            return;
        }

        awaitingFromStorage.AddRange(stacks);
        foreach (var stack in stacks)
        {
            log.Warning($"Save guard took {stack.Quantity} x {stack.ItemId} out of the {origin}: its place was used while its pack is missing. It comes back to the inventory when the pack returns.");
        }
    }

    public void AfterInventoryLateUpdate(InventoryManagerNew inventory)
    {
        if (!flushRequested || inventory == null || !inventory.IsLoaded)
        {
            return;
        }

        flushRequested = false;
        inventory.SaveInventory();
    }

    public void BeforeCommit()
    {
        if (activeLedger is null || activeSlotFile is null || activeSlotFile != CurrentSlotFile())
        {
            return;
        }

        ParkAwaitingItems();
        if (activeLedger.HasPending)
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
        var stored = IdsIn(GamePrefs.GetStringFor(slot, InventoryKey));
        if (stored.IsFailure)
        {
            log.Warning($"Save guard keeps the returned items on hold: {stored.Error}");
            return;
        }

        if (stored.Value.Count == 0)
        {
            log.Warning("Save guard keeps the returned items on hold: the saved inventory could not be read back");
            return;
        }

        if (activeLedger.ConfirmPending(id => stored.Value.Contains(id) || LiveAmount(id) == 0))
        {
            Persist();
        }
    }

    public OrphanLedger? SlotLedger()
    {
        var slotFile = CurrentSlotFile();
        if (slotFile is null)
        {
            return null;
        }

        if (activeLedger is not null && activeSlotFile == slotFile)
        {
            return activeLedger;
        }

        if (peekedSlotFile == slotFile)
        {
            return peekedLedger;
        }

        var peeked = store.Peek(slotFile);
        if (peeked.IsFailure)
        {
            log.Warning($"Save guard cannot read its file for this save yet: {peeked.Error}");
        }

        peekedSlotFile = slotFile;
        peekedLedger = peeked.IsSuccess ? peeked.Value : null;
        return peekedLedger;
    }

    public void ChangeSlotLedger(Func<OrphanLedger, bool> change)
    {
        var slotFile = CurrentSlotFile();
        if (slotFile is null)
        {
            return;
        }

        if (activeLedger is not null && activeSlotFile == slotFile)
        {
            if (change(activeLedger))
            {
                Persist();
            }

            return;
        }

        var loaded = store.Load(slotFile);
        if (loaded.IsFailure)
        {
            ForgetPeekedLedger();
            log.Error($"Save guard could not update its file: {loaded.Error}");
            return;
        }

        if (!change(loaded.Value))
        {
            return;
        }

        var saved = store.Save(slotFile, loaded.Value);
        if (saved.IsFailure)
        {
            log.Error($"Save guard could not write its file: {saved.Error}");
            return;
        }

        peekedSlotFile = slotFile;
        peekedLedger = loaded.Value;
    }

    public void SlotWiped(int slot)
    {
        ForgetPeekedLedger();
        var slotFile = GamePrefs.FileOf(slot);
        if (slotFile == activeSlotFile)
        {
            activeSlotFile = null;
            activeLedger = null;
            commitStarted = false;
            flushRequested = false;
            awaitingFromInventory.Clear();
            awaitingFromStorage.Clear();
        }

        var deleted = store.Delete(slotFile);
        if (deleted.IsFailure)
        {
            log.Warning($"Save guard file of slot {slot} was not removed: {deleted.Error}");
        }
    }

    private void ParkAwaitingItems()
    {
        if (awaitingFromInventory.Count == 0 && awaitingFromStorage.Count == 0)
        {
            return;
        }

        var ready = new List<StoredStack>(awaitingFromStorage);
        awaitingFromStorage.Clear();

        if (awaitingFromInventory.Count > 0)
        {
            var inSave = IdsIn(GamePrefs.GetString(InventoryKey));
            if (inSave.IsFailure)
            {
                log.Warning($"Save guard keeps items from missing packs on hold: {inSave.Error}");
            }
            else
            {
                var stillInSave = awaitingFromInventory.Where(stack => inSave.Value.Contains(stack.ItemId)).ToList();
                ready.AddRange(awaitingFromInventory.Where(stack => !inSave.Value.Contains(stack.ItemId)));
                awaitingFromInventory.Clear();
                awaitingFromInventory.AddRange(stillInSave);
                flushRequested |= stillInSave.Count > 0;
            }
        }

        if (ready.Count == 0)
        {
            return;
        }

        activeLedger!.Replace(Container, activeLedger.ParkedIn(Container).Concat(ready), activeLedger.PendingIn(Container));
        Persist();
    }

    private void ForgetPeekedLedger()
    {
        peekedSlotFile = null;
        peekedLedger = null;
    }

    private static string? CurrentSlotFile() =>
        GamePrefs.UsesFile(GamePrefs.Slot) ? GamePrefs.FileOf(GamePrefs.Slot) : null;

    private static Result<HashSet<string>> IdsIn(string json)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrEmpty(json))
        {
            return Result<HashSet<string>>.Ok(ids);
        }

        InventorySaveData? data;
        try
        {
            data = JsonUtility.FromJson<InventorySaveData>(json);
        }
        catch (ArgumentException exception)
        {
            return Result<HashSet<string>>.Fail($"the inventory in the save could not be parsed: {exception.Message}");
        }

        if (data is null)
        {
            return Result<HashSet<string>>.Fail("the inventory in the save could not be parsed");
        }

        ids.UnionWith((data.items ?? new List<InventorySaveEntry>()).Where(entry => entry is not null).Select(entry => entry.id));
        if (!string.IsNullOrEmpty(data.basketId))
        {
            ids.Add(data.basketId);
        }

        return Result<HashSet<string>>.Ok(ids);
    }

    private int LiveAmount(string globalId)
    {
        var inventory = InventoryManagerNew.Instance;
        if (inventory == null || !inventory.IsLoaded || !registry.TryGet(globalId, out var item))
        {
            return int.MaxValue;
        }

        return inventory.GetAmount((InventoryItemType)item.TypeValue);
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

    private void ReportUnreadable(OrphanLedger ledger)
    {
        foreach (var reason in ledger.UnreadableDesserts)
        {
            log.Warning($"Save guard skipped a dessert record it could not read: {reason}. Its pieces stay usable as a plain dessert; everything else in the file was kept.");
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
