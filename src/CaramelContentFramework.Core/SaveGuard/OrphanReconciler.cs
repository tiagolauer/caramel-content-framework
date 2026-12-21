using System;
using System.Collections.Generic;
using CaramelContentFramework.Core.Content;

namespace CaramelContentFramework.Core.SaveGuard;

public sealed class ReconcileOutcome<TEntry>
{
    public ReconcileOutcome(
        IReadOnlyList<TEntry> kept,
        IReadOnlyList<StoredStack> restored,
        IReadOnlyList<StoredStack> parked,
        IReadOnlyList<StoredStack> newlyParked,
        IReadOnlyList<StoredStack> stillParked)
    {
        Kept = kept;
        Restored = restored;
        Parked = parked;
        NewlyParked = newlyParked;
        StillParked = stillParked;
    }

    public IReadOnlyList<StoredStack> StillParked { get; }

    public IReadOnlyList<TEntry> Kept { get; }

    public IReadOnlyList<StoredStack> Restored { get; }

    public IReadOnlyList<StoredStack> Parked { get; }

    public IReadOnlyList<StoredStack> NewlyParked { get; }

    public bool Changed => Restored.Count > 0 || NewlyParked.Count > 0;
}

public static class OrphanReconciler
{
    public static ReconcileOutcome<TEntry> Reconcile<TEntry>(
        IEnumerable<TEntry> current,
        Func<TEntry, StoredStack?> describe,
        IEnumerable<StoredStack> parked,
        Func<string, bool> isAvailable)
    {
        var kept = new List<TEntry>();
        var newlyParked = new List<StoredStack>();
        foreach (var entry in current)
        {
            var stack = describe(entry);
            if (stack is null || !ContentId.IsFrameworkId(stack.ItemId) || isAvailable(stack.ItemId))
            {
                kept.Add(entry);
                continue;
            }

            if (stack.Quantity > 0)
            {
                newlyParked.Add(stack);
            }
        }

        var restored = new List<StoredStack>();
        var stillParked = new List<StoredStack>();
        foreach (var stack in StoredStack.Merge(parked))
        {
            if (isAvailable(stack.ItemId))
            {
                restored.Add(stack);
            }
            else
            {
                stillParked.Add(stack);
            }
        }

        var previouslyParked = StoredStack.Merge(stillParked);
        stillParked.AddRange(newlyParked);
        return new ReconcileOutcome<TEntry>(
            kept,
            restored,
            StoredStack.Merge(stillParked),
            StoredStack.Merge(newlyParked),
            previouslyParked);
    }
}
