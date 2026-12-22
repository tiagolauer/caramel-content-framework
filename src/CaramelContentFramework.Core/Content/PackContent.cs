using System.Collections.Generic;

namespace CaramelContentFramework.Core.Content;

public sealed class PackContent
{
    private readonly List<ItemDefinition> items = new();
    private readonly List<DessertDefinition> desserts = new();

    public IReadOnlyList<ItemDefinition> Items => items;

    public IReadOnlyList<DessertDefinition> Desserts => desserts;

    public void AddItem(ItemDefinition item) => items.Add(item);

    public void AddDessert(DessertDefinition dessert) => desserts.Add(dessert);
}
