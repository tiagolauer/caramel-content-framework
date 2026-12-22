using System;
using System.Collections.Generic;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Infrastructure;
using CaramelContentFramework.Runtime;
using UnityEngine;

namespace CaramelContentFramework.Adapters;

public sealed class DessertAdapter : IGameAdapter
{
    private const string KindsGetter = "get_Kinds";
    private const string ApplySaveEntriesMethod = "ApplySaveEntries";

    private static DessertRuntime? runtime;

    public DessertAdapter(DessertRuntime dessertRuntime)
    {
        runtime = dessertRuntime;
    }

    public string Name => "Desserts";

    public Result Install(HarmonyPatcher patcher)
    {
        foreach (var applied in Patches(patcher))
        {
            if (applied.IsFailure)
            {
                return applied;
            }
        }

        return Result.Ok();
    }

    private static IEnumerable<Result> Patches(HarmonyPatcher patcher)
    {
        var self = typeof(DessertAdapter);
        var kind = new[] { typeof(DessertKind) };
        var kindAndStage = new[] { typeof(DessertKind), typeof(int) };
        var idAndKind = new[] { typeof(string), typeof(DessertKind).MakeByRefType() };

        yield return patcher.Postfix(typeof(DessertCatalog), KindsGetter, Type.EmptyTypes, self, nameof(KindsPostfix));
        yield return patcher.Postfix(typeof(DessertCatalog), nameof(DessertCatalog.TryGet), idAndKind, self, nameof(TryGetPostfix));
        yield return patcher.Prefix(typeof(DessertItems), nameof(DessertItems.IconOf), kind, self, nameof(IconOfPrefix));
        yield return patcher.Prefix(typeof(DessertPictures), nameof(DessertPictures.Held), kindAndStage, self, nameof(PicturePrefix));
        yield return patcher.Prefix(typeof(DessertPictures), nameof(DessertPictures.Plate), kindAndStage, self, nameof(PicturePrefix));
        yield return patcher.Prefix(typeof(InventoryManagerNew), ApplySaveEntriesMethod, new[] { typeof(InventorySaveData) }, self, nameof(InventoryLoadPrefix));
    }

    private static void KindsPostfix(ref DessertKind[] __result)
    {
        if (runtime is not null && __result is not null)
        {
            __result = runtime.Extend(__result);
        }
    }

    private static void TryGetPostfix(string id, ref DessertKind kind, ref bool __result)
    {
        if (__result || runtime is null)
        {
            return;
        }

        __result = runtime.TryResolveOrphan(id, out kind);
    }

    private static bool IconOfPrefix(ref DessertKind kind, ref Sprite? __result)
    {
        if (runtime is null || !DessertRuntime.IsFrameworkKind(kind.Id))
        {
            return true;
        }

        var icon = runtime.IconOf(kind.Id);
        if (icon != null)
        {
            __result = icon;
            return false;
        }

        if (runtime.TryFormOf(kind.Id, out var form))
        {
            kind = form;
        }

        return true;
    }

    private static void PicturePrefix(ref DessertKind kind)
    {
        if (runtime is not null && DessertRuntime.IsFrameworkKind(kind.Id) && runtime.TryFormOf(kind.Id, out var form))
        {
            kind = form;
        }
    }

    private static void InventoryLoadPrefix()
    {
        if (runtime is null)
        {
            return;
        }

        GamePrefs.BeforeCommit -= OnBeforeCommit;
        GamePrefs.BeforeCommit += OnBeforeCommit;
        runtime.AnnounceOrphans();
    }

    private static void OnBeforeCommit() => runtime?.RememberInstalled();
}
