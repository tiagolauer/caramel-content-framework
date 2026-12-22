using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Registry;

namespace CaramelContentFramework.Core.Reloading;

public sealed record ReloadPlan(
    IReadOnlyList<ItemDefinition> Added,
    IReadOnlyList<ItemDefinition> Changed,
    IReadOnlyList<string> Missing,
    IReadOnlyList<string> AppliedPackIds,
    IReadOnlyList<string> HeldPackIds);

public static class ReloadPlanner
{
    public static ReloadPlan Plan(ContentRegistry registry, IReadOnlyCollection<string> packItemIds, LoadReport fresh)
    {
        var applied = fresh.Packs.Where(pack => pack.ErrorCount == 0).ToArray();
        var held = fresh.Packs
            .Where(pack => pack.ErrorCount > 0)
            .Select(pack => pack.Manifest.Id)
            .Concat(fresh.Rejected.Select(rejected => rejected.Id))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var added = new List<ItemDefinition>();
        var changed = new List<ItemDefinition>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var definition in applied.SelectMany(pack => pack.Content.Items))
        {
            var globalId = definition.Id.Global;
            seen.Add(globalId);
            if (!registry.TryGet(globalId, out var current))
            {
                added.Add(definition);
                continue;
            }

            if (!current.Definition.Equals(definition))
            {
                changed.Add(definition);
            }
        }

        var missing = packItemIds
            .Where(globalId => !seen.Contains(globalId) && !IsHeld(registry, globalId, held))
            .OrderBy(globalId => globalId, StringComparer.Ordinal)
            .ToArray();
        return new ReloadPlan(added, changed, missing, applied.Select(pack => pack.Manifest.Id).ToArray(), held);
    }

    private static bool IsHeld(ContentRegistry registry, string globalId, IReadOnlyCollection<string> heldPackIds) =>
        registry.TryGet(globalId, out var item) && heldPackIds.Contains(item.Definition.Id.PackId);
}
