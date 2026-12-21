using System;
using System.Collections.Generic;

namespace CaramelContentFramework.Core.Registry;

public sealed class SyntheticTypeAllocator
{
    public const int DefaultBase = 0x40000000;
    public const int DefaultSpan = 0x0FFFFFFF;

    private const uint FnvOffset = 2166136261;
    private const uint FnvPrime = 16777619;

    private readonly int baseValue;
    private readonly int span;
    private readonly Dictionary<string, int> byId = new(StringComparer.Ordinal);
    private readonly HashSet<int> used = new();

    public SyntheticTypeAllocator(int baseValue = DefaultBase, int span = DefaultSpan)
    {
        if (baseValue <= 0 || span <= 0 || (long)baseValue + span > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(baseValue), "The synthetic range must be positive and fit in an int.");
        }

        this.baseValue = baseValue;
        this.span = span;
    }

    public int Count => byId.Count;

    public bool IsSynthetic(int value) => value >= baseValue && value < baseValue + span;

    public int Allocate(string globalId)
    {
        if (byId.TryGetValue(globalId, out var existing))
        {
            return existing;
        }

        if (used.Count >= span)
        {
            throw new InvalidOperationException("The synthetic type range is full.");
        }

        var offset = (int)(Hash(globalId) % (uint)span);
        var candidate = baseValue + offset;
        while (used.Contains(candidate))
        {
            offset = (offset + 1) % span;
            candidate = baseValue + offset;
        }

        used.Add(candidate);
        byId[globalId] = candidate;
        return candidate;
    }

    public static uint Hash(string value)
    {
        var hash = FnvOffset;
        foreach (var character in value)
        {
            hash ^= character;
            hash *= FnvPrime;
        }

        return hash;
    }
}
