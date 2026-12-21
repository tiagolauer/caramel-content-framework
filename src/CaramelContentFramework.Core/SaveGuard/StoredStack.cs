using System;
using System.Collections.Generic;
using System.Linq;

namespace CaramelContentFramework.Core.SaveGuard;

public sealed record StoredStack(string ItemId, int Quantity)
{
    public static IReadOnlyList<StoredStack> Merge(IEnumerable<StoredStack> stacks) =>
        stacks
            .Where(stack => stack.Quantity > 0)
            .GroupBy(stack => stack.ItemId, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new StoredStack(group.Key, group.Sum(stack => stack.Quantity)))
            .ToArray();
}
