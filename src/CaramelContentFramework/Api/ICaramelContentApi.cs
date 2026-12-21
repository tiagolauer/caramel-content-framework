using System.Collections.Generic;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Api;

public interface ICaramelContentApi
{
    string FrameworkVersion { get; }

    IReadOnlyCollection<string> LoadedPackIds { get; }

    Result<InventoryItemType> RegisterItem(ItemDefinition definition);

    bool TryGetItemType(string globalId, out InventoryItemType type);

    bool IsFrameworkItem(InventoryItemType type);

    Result AddTranslations(string ownerId, string languageCode, IReadOnlyDictionary<string, string> entries);
}
