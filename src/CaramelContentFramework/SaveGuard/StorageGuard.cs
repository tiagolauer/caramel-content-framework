using System;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Registry;
using CaramelContentFramework.Infrastructure;

namespace CaramelContentFramework.SaveGuard;

public sealed class StorageGuard
{
    private readonly ContentRegistry registry;
    private readonly InventoryGuard inventoryGuard;
    private readonly IFrameworkLog log;

    public StorageGuard(ContentRegistry registry, InventoryGuard inventoryGuard, IFrameworkLog log)
    {
        this.registry = registry;
        this.inventoryGuard = inventoryGuard;
        this.log = log;
    }

    public static bool MayHoldPackItems(string? raw) =>
        raw is not null && raw.IndexOf(ContentId.Prefix, StringComparison.Ordinal) >= 0;

    public void AfterWrite(IStorageFormat format, string previous, Action<string> rememberRaw)
    {
        if (!MayHoldPackItems(previous))
        {
            return;
        }

        StorageMerge merge;
        try
        {
            merge = format.Keep(previous, GamePrefs.GetString(format.SaveKey), IsHidden);
        }
        catch (ArgumentException exception)
        {
            log.Error($"Save guard could not read the {format.Name} in the save ({exception.Message}). Items from missing packs kept there may be lost when the game saves.");
            return;
        }

        if (merge.Raw is null)
        {
            return;
        }

        GamePrefs.SetString(format.SaveKey, merge.Raw);
        rememberRaw(merge.Raw);
        inventoryGuard.HoldUntilCommit(merge.Displaced, format.Name);
    }

    private bool IsHidden(string? id) => ContentId.IsFrameworkId(id) && !registry.Contains(id!);
}
