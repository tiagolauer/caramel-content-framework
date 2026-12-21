using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using CaramelContentFramework.Adapters;
using CaramelContentFramework.Api;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.IO;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Registry;
using CaramelContentFramework.Core.Versioning;
using CaramelContentFramework.Infrastructure;
using CaramelContentFramework.Runtime;
using CaramelContentFramework.SaveGuard;
using HarmonyLib;

namespace CaramelContentFramework;

[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
public sealed class CaramelContentPlugin : BaseUnityPlugin
{
    private const string GeneralSection = "General";
    private const string ReportFolderName = "CaramelContentFramework";

    private ConfigEntry<bool>? writeReport;

    private void Awake()
    {
        writeReport = Config.Bind(GeneralSection, "WriteReport", true, $"Write BepInEx/{ReportFolderName}/{ReportWriter.FileName} with every pack, item and problem found at startup.");

        var log = new BepInExLog(Logger);
        var kept = SessionKeeper.KeepAlive(gameObject);
        if (kept.IsFailure)
        {
            log.Warning($"BepInEx plugins may stop when a game starts: {kept.Error}");
        }

        var frameworkVersion = SemanticVersion.Parse(PluginInfo.Version).Value;
        var loader = new PackLoader(new PhysicalFileSystem(), frameworkVersion, ContentFileReader.CreateDefault());
        var report = loader.Load(Paths.PluginPath);

        var registry = new ContentRegistry(new SyntheticTypeAllocator());
        var registrationErrors = RegisterPackItems(report, registry);
        var runtime = new ContentRuntime(registry, report.Localization, new SpriteLibrary(log));
        var guard = new InventoryGuard(registry, new SaveLedgerStore(), log);
        var storageGuard = new StorageGuard(registry, guard, log);

        var host = new AdapterHost(name => new HarmonyPatcher(new Harmony($"{PluginInfo.Guid}.{Slug(name)}")), log);
        host.InstallAll(new IGameAdapter[]
        {
            new ItemDatabaseAdapter(runtime),
            new FoodAdapter(runtime),
            new KateShopAdapter(runtime),
            new LocalizationAdapter(report.Localization, log),
            new SaveGuardAdapter(guard),
            new StorageGuardAdapter(new ChestFormat(), storageGuard),
            new StorageGuardAdapter(new ShelfFormat(), storageGuard),
            new StorageGuardAdapter(new WaiterFormat(), storageGuard)
        });

        var packIds = report.Packs.Select(pack => pack.Manifest.Id).ToArray();
        CaramelContent.Publish(new CaramelContentApi(registry, report.Localization, packIds, log));

        var reporter = new ReportWriter(Paths.PluginPath, log);
        reporter.LogSummary(report, host.Statuses, registrationErrors);
        if (writeReport.Value)
        {
            var written = reporter.WriteFile(Path.Combine(Paths.BepInExRootPath, ReportFolderName), report, host.Statuses, registrationErrors);
            if (written.IsFailure)
            {
                log.Warning(written.Error!);
            }
        }
    }

    private static IReadOnlyList<string> RegisterPackItems(LoadReport report, ContentRegistry registry)
    {
        var errors = new List<string>();
        foreach (var item in report.Items)
        {
            var registered = registry.Register(item);
            if (registered.IsFailure)
            {
                errors.Add(registered.Error!);
            }
        }

        return errors;
    }

    private static string Slug(string name) =>
        new string(name.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
}
