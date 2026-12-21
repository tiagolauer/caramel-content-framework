using System;
using System.Collections.Generic;
using System.Linq;

namespace CaramelContentFramework.Core.SaveGuard;

public sealed class KeepOutcome
{
    public KeepOutcome(IReadOnlyList<string> entries, IReadOnlyList<StoredStack> kept, IReadOnlyList<StoredStack> displaced)
    {
        Entries = entries;
        Kept = kept;
        Displaced = displaced;
    }

    public IReadOnlyList<string> Entries { get; }

    public IReadOnlyList<StoredStack> Kept { get; }

    public IReadOnlyList<StoredStack> Displaced { get; }

    public bool Changed => Kept.Count > 0 || Displaced.Count > 0;
}

public static class HiddenEntryKeeper
{
    public static KeepOutcome Keep(IEnumerable<string> previous, IEnumerable<string> current, Func<string, bool> isHidden)
    {
        var entries = current.Where(entry => !string.IsNullOrEmpty(entry)).ToList();
        var taken = new HashSet<int>(entries.Select(StorageSlot.TryParse).OfType<StorageSlot>().Select(slot => slot.Slot));
        var kept = new List<StoredStack>();
        var displaced = new List<StoredStack>();

        foreach (var entry in previous)
        {
            var slot = StorageSlot.TryParse(entry);
            if (slot is null || !isHidden(slot.ItemId))
            {
                continue;
            }

            if (!taken.Add(slot.Slot))
            {
                displaced.Add(slot.AsStack());
                continue;
            }

            entries.Add(entry);
            kept.Add(slot.AsStack());
        }

        return new KeepOutcome(entries, StoredStack.Merge(kept), StoredStack.Merge(displaced));
    }

    public static IReadOnlyList<StoredStack> HiddenIn(IEnumerable<string> entries, Func<string, bool> isHidden) =>
        StoredStack.Merge(entries
            .Select(StorageSlot.TryParse)
            .OfType<StorageSlot>()
            .Where(slot => isHidden(slot.ItemId))
            .Select(slot => slot.AsStack()));
}
