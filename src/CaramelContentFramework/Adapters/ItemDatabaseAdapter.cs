using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Infrastructure;
using CaramelContentFramework.Runtime;

namespace CaramelContentFramework.Adapters;

public sealed class ItemDatabaseAdapter : IGameAdapter
{
    private static ContentRuntime? runtime;

    public ItemDatabaseAdapter(ContentRuntime contentRuntime)
    {
        runtime = contentRuntime;
    }

    public string Name => "Items";

    public Result Install(HarmonyPatcher patcher)
    {
        var byType = patcher.Prefix(
            typeof(ItemDatabase),
            nameof(ItemDatabase.GetItemData),
            new[] { typeof(InventoryItemType) },
            typeof(ItemDatabaseAdapter),
            nameof(GetItemDataPrefix));
        if (byType.IsFailure)
        {
            return byType;
        }

        return patcher.Prefix(
            typeof(ItemDatabase),
            nameof(ItemDatabase.GetItemDataById),
            new[] { typeof(string) },
            typeof(ItemDatabaseAdapter),
            nameof(GetItemDataByIdPrefix));
    }

    private static bool GetItemDataPrefix(InventoryItemType type, ref InventoryItemData __result)
    {
        if (runtime is null || !runtime.TryGetItemData(type, out var data))
        {
            return true;
        }

        __result = data;
        return false;
    }

    private static bool GetItemDataByIdPrefix(string id, ref InventoryItemData? __result)
    {
        if (runtime is null || !ContentId.IsFrameworkId(id))
        {
            return true;
        }

        __result = runtime.ItemDataById(id);
        return false;
    }
}
