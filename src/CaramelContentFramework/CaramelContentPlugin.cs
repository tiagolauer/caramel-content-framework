using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using CaramelContentFramework.Adapters;
using CaramelContentFramework.Api;
using CaramelContentFramework.Core;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.IO;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Registry;
using CaramelContentFramework.Core.Versioning;
using CaramelContentFramework.Infrastructure;
using CaramelContentFramework.Runtime;
using CaramelContentFramework.Runtime.HotReload;
using CaramelContentFramework.SaveGuard;
using HarmonyLib;

namespace CaramelContentFramework;

[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
public sealed class CaramelContentPlugin : BaseUnityPlugin
{
    private const string GeneralSection = "General";
    private const string ReportFolderName = "CaramelContentFramework";

    private ConfigEntry<bool>? writeReport;
    private ConfigEntry<bool>? hotReload;

    private void Awake()
    {
        writeReport = Config.Bind(GeneralSection, "WriteReport", true, $"Write BepInEx/{ReportFolderName}/{ReportWriter.FileName} with every pack, item and problem found at startup.");
        hotReload = Config.Bind(
            FrameworkIdentity.DevSection,
            FrameworkIdentity.HotReloadKey,
            false,
            "For pack authors. Applies saved JSON and PNG files of content packs while the game runs. A pack with an error keeps its last good version. Removed items, removed packs and new languages need a restart.");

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
        var sprites = new SpriteLibrary(log, hotReload.Value);
        var runtime = new ContentRuntime(registry, report.Localization, sprites);
        var guard = new InventoryGuard(registry, new SaveLedgerStore(), log);
        var storageGuard = new StorageGuard(registry, guard, log);
        var desserts = new DessertRuntime(report.Desserts, sprites, guard, log);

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
            new StorageGuardAdapter(new WaiterFormat(), storageGuard),
            new DessertAdapter(desserts)
        });

        var packIds = report.Packs.Select(pack => pack.Manifest.Id).ToArray();
        CaramelContent.Publish(new CaramelContentApi(registry, report.Localization, packIds, log));

        var reporter = new ReportWriter(Paths.PluginPath, log);
        reporter.LogSummary(report, host.Statuses, registrationErrors);
        WriteReport(reporter, report, host.Statuses, registrationErrors, log);

        if (!hotReload.Value)
        {
            return;
        }

        var services = new HotReloadServices(loader, Paths.PluginPath, registry, runtime, sprites, report.Localization, reporter, new KateShopRefresher(log), new GameToast(log), log);
        var reloader = new HotReloader(services, report, (fresh, problems) => WriteReport(reporter, fresh, host.Statuses, problems, log));
        gameObject.AddComponent<HotReloadBehaviour>().Begin(reloader);
        log.Info($"Hot reload is on: saved pack files are applied while the game runs. Turn it off with {FrameworkIdentity.HotReloadKey} = false in BepInEx/config/{FrameworkIdentity.ConfigFileName}");
    }

    private void WriteReport(
        ReportWriter reporter,
        LoadReport report,
        IReadOnlyList<AdapterStatus> adapters,
        IReadOnlyList<string> registrationErrors,
        IFrameworkLog log)
    {
        if (writeReport is null || !writeReport.Value)
        {
            return;
        }

        var written = reporter.WriteFile(Path.Combine(Paths.BepInExRootPath, ReportFolderName), report, adapters, registrationErrors);
        if (written.IsFailure)
        {
            log.Warning(written.Error!);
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
