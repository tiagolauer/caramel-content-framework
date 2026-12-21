using System.Collections.Generic;
using System.IO;
using System.Linq;
using CaramelContentFramework.Adapters;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Localization;
using CaramelContentFramework.Core.Packs;
using CaramelContentFramework.Core.Registry;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Infrastructure;

namespace CaramelContentFramework.Api;

internal sealed class CaramelContentApi : ICaramelContentApi
{
    private const string ApiSource = "C# API";

    private readonly ContentRegistry registry;
    private readonly LocalizationCatalog localization;
    private readonly IReadOnlyCollection<string> loadedPackIds;
    private readonly IFrameworkLog log;

    public CaramelContentApi(
        ContentRegistry registry,
        LocalizationCatalog localization,
        IReadOnlyCollection<string> loadedPackIds,
        IFrameworkLog log)
    {
        this.registry = registry;
        this.localization = localization;
        this.loadedPackIds = loadedPackIds;
        this.log = log;
    }

    public string FrameworkVersion => PluginInfo.Version;

    public IReadOnlyCollection<string> LoadedPackIds => loadedPackIds;

    public Result<InventoryItemType> RegisterItem(ItemDefinition definition)
    {
        var valid = ItemDefinitionValidator.Validate(definition, File.Exists);
        if (valid.IsFailure)
        {
            log.Error($"{ApiSource}: item rejected: {valid.Error}");
            return Result<InventoryItemType>.Fail(valid.Error!);
        }

        var registered = registry.Register(definition);
        if (registered.IsFailure)
        {
            log.Error($"{ApiSource}: item rejected: {registered.Error}");
            return Result<InventoryItemType>.Fail(registered.Error!);
        }

        log.Info($"{ApiSource}: registered {definition.Id}");
        return Result<InventoryItemType>.Ok((InventoryItemType)registered.Value.TypeValue);
    }

    public bool TryGetItemType(string globalId, out InventoryItemType type)
    {
        type = InventoryItemType.None;
        if (!registry.TryGet(globalId, out var item))
        {
            return false;
        }

        type = (InventoryItemType)item.TypeValue;
        return true;
    }

    public bool IsFrameworkItem(InventoryItemType type) =>
        registry.IsSyntheticType((int)type) && registry.TryGet((int)type, out _);

    public Result AddTranslations(string ownerId, string languageCode, IReadOnlyDictionary<string, string> entries)
    {
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Result.Fail("ownerId is required so conflicts can name who added each text");
        }

        var code = (languageCode ?? string.Empty).Trim().ToLowerInvariant();
        if (!PackRules.LanguageCodePattern.IsMatch(code))
        {
            return Result.Fail($"\"{languageCode}\" is not {PackRules.LanguageCodeHint}");
        }

        if (entries is null || entries.Count == 0)
        {
            return Result.Fail("there are no texts to add");
        }

        var diagnostics = new DiagnosticBag();
        var valid = entries
            .Where(pair => !string.IsNullOrWhiteSpace(pair.Key) && pair.Value is not null)
            .ToDictionary(pair => pair.Key, pair => pair.Value, System.StringComparer.Ordinal);
        localization.AddEntries(ownerId, code, valid, diagnostics, new SourceLocation(ApiSource));
        foreach (var diagnostic in diagnostics.All)
        {
            log.Warning(diagnostic.ToString());
        }

        LocalizationAdapter.Refresh();
        return Result.Ok();
    }
}
