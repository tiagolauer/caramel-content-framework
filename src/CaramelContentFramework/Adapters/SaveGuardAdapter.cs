using System;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Infrastructure;
using CaramelContentFramework.SaveGuard;

namespace CaramelContentFramework.Adapters;

public sealed class SaveGuardAdapter : IGameAdapter
{
    private const string ApplySaveEntriesMethod = "ApplySaveEntries";
    private const string WriteMethod = "Write";
    private const string LateUpdateMethod = "LateUpdate";

    private static InventoryGuard? guard;

    public SaveGuardAdapter(InventoryGuard inventoryGuard)
    {
        guard = inventoryGuard;
    }

    public string Name => "Save guard";

    public Result Install(HarmonyPatcher patcher)
    {
        var load = patcher.Prefix(
            typeof(InventoryManagerNew),
            ApplySaveEntriesMethod,
            new[] { typeof(InventorySaveData) },
            typeof(SaveGuardAdapter),
            nameof(ApplySaveEntriesPrefix));
        if (load.IsFailure)
        {
            return load;
        }

        var flush = patcher.Postfix(typeof(InventoryManagerNew), LateUpdateMethod, Type.EmptyTypes, typeof(SaveGuardAdapter), nameof(LateUpdatePostfix));
        if (flush.IsFailure)
        {
            return flush;
        }

        var written = patcher.Postfix(typeof(GamePrefs), WriteMethod, null, typeof(SaveGuardAdapter), nameof(WritePostfix));
        if (written.IsFailure)
        {
            return written;
        }

        return patcher.Postfix(
            typeof(GamePrefs),
            nameof(GamePrefs.WipeSlot),
            new[] { typeof(int) },
            typeof(SaveGuardAdapter),
            nameof(WipeSlotPostfix));
    }

    private static void ApplySaveEntriesPrefix(InventorySaveData? data)
    {
        if (guard is null)
        {
            return;
        }

        GamePrefs.BeforeCommit -= OnBeforeCommit;
        GamePrefs.BeforeCommit += OnBeforeCommit;
        guard.BeforeInventoryLoad(data);
    }

    private static void OnBeforeCommit() => guard?.BeforeCommit();

    private static void LateUpdatePostfix(InventoryManagerNew __instance) => guard?.AfterInventoryLateUpdate(__instance);

    private static void WritePostfix(int forSlot, bool __result) => guard?.AfterSlotWritten(forSlot, __result);

    private static void WipeSlotPostfix(int forSlot) => guard?.SlotWiped(forSlot);
}
