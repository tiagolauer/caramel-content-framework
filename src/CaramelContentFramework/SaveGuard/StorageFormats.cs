using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.SaveGuard;
using UnityEngine;

namespace CaramelContentFramework.SaveGuard;

public sealed class StorageMerge
{
    public static readonly StorageMerge Unchanged = new(null, Array.Empty<StoredStack>());

    public StorageMerge(string? raw, IReadOnlyList<StoredStack> displaced)
    {
        Raw = raw;
        Displaced = displaced;
    }

    public string? Raw { get; }

    public IReadOnlyList<StoredStack> Displaced { get; }
}

public interface IStorageFormat
{
    string Name { get; }

    Type StorageType { get; }

    string SaveKey { get; }

    StorageMerge Keep(string previous, string current, Func<string, bool> isHidden);
}

public sealed class ShelfFormat : IStorageFormat
{
    private const char Separator = ';';

    public string Name => "big shelf";

    public Type StorageType => typeof(ShelfStorage);

    public string SaveKey => ShelfStorage.SaveKey;

    public StorageMerge Keep(string previous, string current, Func<string, bool> isHidden)
    {
        var outcome = HiddenEntryKeeper.Keep(Entries(previous), Entries(current), isHidden);
        return outcome.Changed
            ? new StorageMerge(string.Join(Separator.ToString(), outcome.Entries), outcome.Displaced)
            : StorageMerge.Unchanged;
    }

    private static string[] Entries(string raw) =>
        string.IsNullOrEmpty(raw) ? Array.Empty<string>() : raw.Split(Separator);
}

public sealed class WaiterFormat : IStorageFormat
{
    public string Name => "waiter's storage";

    public Type StorageType => typeof(WaiterStorage);

    public string SaveKey => WaiterStorage.SaveKey;

    public StorageMerge Keep(string previous, string current, Func<string, bool> isHidden)
    {
        var outcome = HiddenEntryKeeper.Keep(Entries(previous), Entries(current), isHidden);
        if (!outcome.Changed)
        {
            return StorageMerge.Unchanged;
        }

        var raw = outcome.Entries.Count == 0 ? string.Empty : JsonUtility.ToJson(new WaiterDb { slots = outcome.Entries.ToArray() });
        return new StorageMerge(raw, outcome.Displaced);
    }

    private static string[] Entries(string raw) =>
        string.IsNullOrEmpty(raw) ? Array.Empty<string>() : JsonUtility.FromJson<WaiterDb>(raw)?.slots ?? Array.Empty<string>();
}

public sealed class ChestFormat : IStorageFormat
{
    private const int LabelQuantity = 1;

    public string Name => "chests";

    public Type StorageType => typeof(ChestStorage);

    public string SaveKey => ChestStorage.SaveKey;

    public StorageMerge Keep(string previous, string current, Func<string, bool> isHidden)
    {
        var before = Read(previous);
        var after = Read(current);
        var chestsNow = after.chests
            .Where(chest => chest is not null && !string.IsNullOrEmpty(chest.id))
            .GroupBy(chest => chest.id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        var changed = false;
        var displaced = new List<StoredStack>();
        foreach (var chest in before.chests.Where(chest => chest is not null && !string.IsNullOrEmpty(chest.id)))
        {
            if (!chestsNow.TryGetValue(chest.id, out var now))
            {
                displaced.AddRange(HiddenEntryKeeper.HiddenIn(chest.slots ?? Array.Empty<string>(), isHidden));
                if (isHidden(chest.label))
                {
                    displaced.Add(new StoredStack(chest.label, LabelQuantity));
                }

                continue;
            }

            var outcome = HiddenEntryKeeper.Keep(chest.slots ?? Array.Empty<string>(), now.slots ?? Array.Empty<string>(), isHidden);
            if (outcome.Changed)
            {
                now.slots = outcome.Entries.ToArray();
                displaced.AddRange(outcome.Displaced);
                changed = true;
            }

            if (!isHidden(chest.label) || now.label == chest.label)
            {
                continue;
            }

            if (string.IsNullOrEmpty(now.label))
            {
                now.label = chest.label;
            }
            else
            {
                displaced.Add(new StoredStack(chest.label, LabelQuantity));
            }

            changed = true;
        }

        changed |= displaced.Count > 0;
        return changed ? new StorageMerge(JsonUtility.ToJson(after), StoredStack.Merge(displaced)) : StorageMerge.Unchanged;
    }

    private static ChestDb Read(string raw)
    {
        var db = string.IsNullOrEmpty(raw) ? null : JsonUtility.FromJson<ChestDb>(raw);
        db ??= new ChestDb();
        db.chests ??= new List<ChestRecord>();
        return db;
    }
}
