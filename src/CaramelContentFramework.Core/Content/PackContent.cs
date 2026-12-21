using System.Collections.Generic;

namespace CaramelContentFramework.Core.Content;

public sealed class PackContent
{
    private readonly List<ItemDefinition> items = new();

    public IReadOnlyList<ItemDefinition> Items => items;

    public void AddItem(ItemDefinition item) => items.Add(item);
}
