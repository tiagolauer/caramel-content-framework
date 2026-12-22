using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.Registry;

public sealed record RegisteredItem(ItemDefinition Definition, int TypeValue)
{
    public string GlobalId => Definition.Id.Global;
}

public sealed class ContentRegistry
{
    private readonly SyntheticTypeAllocator allocator;
    private readonly Dictionary<string, RegisteredItem> byId = new(StringComparer.Ordinal);
    private readonly Dictionary<int, RegisteredItem> byType = new();
    private readonly List<RegisteredItem> ordered = new();

    public ContentRegistry(SyntheticTypeAllocator allocator)
    {
        this.allocator = allocator;
    }

    public event Action<RegisteredItem>? ItemRegistered;

    public IReadOnlyList<RegisteredItem> Items => ordered;

    public IReadOnlyCollection<string> PackIds => ordered.Select(item => item.Definition.Id.PackId).Distinct(StringComparer.Ordinal).ToArray();

    public Result<RegisteredItem> Register(ItemDefinition definition)
    {
        if (definition is null)
        {
            return Result<RegisteredItem>.Fail("the item definition is missing");
        }

        var globalId = definition.Id.Global;
        if (byId.ContainsKey(globalId))
        {
            return Result<RegisteredItem>.Fail($"{globalId} is already registered");
        }

        var registered = new RegisteredItem(definition, allocator.Allocate(globalId));
        byId[globalId] = registered;
        byType[registered.TypeValue] = registered;
        ordered.Add(registered);
        ItemRegistered?.Invoke(registered);
        return Result<RegisteredItem>.Ok(registered);
    }

    public Result<RegisteredItem> Replace(ItemDefinition definition)
    {
        if (definition is null)
        {
            return Result<RegisteredItem>.Fail("the item definition is missing");
        }

        var globalId = definition.Id.Global;
        if (!byId.TryGetValue(globalId, out var existing))
        {
            return Result<RegisteredItem>.Fail($"{globalId} is not registered");
        }

        var replaced = existing with { Definition = definition };
        byId[globalId] = replaced;
        byType[replaced.TypeValue] = replaced;
        ordered[ordered.IndexOf(existing)] = replaced;
        return Result<RegisteredItem>.Ok(replaced);
    }

    public bool TryGet(string globalId, out RegisteredItem item) => byId.TryGetValue(globalId, out item!);

    public bool TryGet(int typeValue, out RegisteredItem item) => byType.TryGetValue(typeValue, out item!);

    public bool Contains(string globalId) => byId.ContainsKey(globalId);

    public bool IsSyntheticType(int typeValue) => allocator.IsSynthetic(typeValue);
}
