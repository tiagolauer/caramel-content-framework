using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CaramelContentFramework.Adapters;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Localization;
using CaramelContentFramework.Core.Registry;
using CaramelContentFramework.Core.Reloading;
using CaramelContentFramework.Infrastructure;

namespace CaramelContentFramework.Runtime.HotReload;

public sealed record HotReloadServices(
    PackLoader Loader,
    string SearchRoot,
    ContentRegistry Registry,
    ContentRuntime Runtime,
    SpriteLibrary Sprites,
    LocalizationCatalog Localization,
    ReportWriter Reporter,
    KateShopRefresher Shop,
    GameToast Toast,
    IFrameworkLog Log);

public sealed class HotReloader
{
    private const string Prefix = "Hot reload";

    private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg" };

    private readonly HotReloadServices services;
    private readonly Action<LoadReport, IReadOnlyList<string>> publishReport;
    private readonly PackFolderScanner scanner;
    private readonly ReloadGate gate;
    private readonly HashSet<string> packItemIds;
    private readonly IReadOnlyList<DessertDefinition> startupDesserts;
    private IReadOnlyList<DessertDefinition> noticedDesserts;

    public HotReloader(HotReloadServices services, LoadReport loaded, Action<LoadReport, IReadOnlyList<string>> publishReport)
    {
        this.services = services;
        this.publishReport = publishReport;
        startupDesserts = loaded.Desserts;
        noticedDesserts = startupDesserts;
        scanner = new PackFolderScanner(services.SearchRoot);
        var first = scanner.Scan();
        gate = new ReloadGate(first.IsSuccess ? first.Value : FolderSnapshot.Empty);
        packItemIds = new HashSet<string>(
            loaded.Items.Select(item => item.Id.Global).Where(services.Registry.Contains),
            StringComparer.Ordinal);
    }

    public void Poll()
    {
        var scanned = scanner.Scan();
        if (scanned.IsFailure)
        {
            services.Log.Debug($"{Prefix}: the pack folders could not be read this time ({scanned.Error}); trying again");
            return;
        }

        var change = gate.Observe(scanned.Value);
        if (change is null)
        {
            return;
        }

        Apply(change);
    }

    private void Apply(FolderChange change)
    {
        var report = services.Loader.Load(services.SearchRoot);
        var plan = ReloadPlanner.Plan(services.Registry, packItemIds, report);
        var problems = new List<string>();

        foreach (var definition in plan.Added)
        {
            var registered = services.Registry.Register(definition);
            if (registered.IsFailure)
            {
                problems.Add(registered.Error!);
                continue;
            }

            packItemIds.Add(definition.Id.Global);
        }

        foreach (var definition in plan.Changed)
        {
            var replaced = services.Registry.Replace(definition);
            if (replaced.IsFailure)
            {
                problems.Add(replaced.Error!);
            }
        }

        var images = change.ChangedFiles.Where(IsImage).ToArray();
        foreach (var image in images)
        {
            services.Sprites.Reload(image);
        }

        services.Runtime.Refresh();
        services.Shop.Apply(services.Runtime.KateShopGoods(false));
        services.Localization.ReplaceEntriesOf(plan.AppliedPackIds, report.Localization);
        LocalizationAdapter.Refresh();

        Announce(report, plan, change.ChangedFiles.Count + change.RemovedFiles.Count, images.Length, problems);
    }

    private bool DessertsNeedARestart(LoadReport report)
    {
        var fresh = report.Desserts;
        if (fresh.SequenceEqual(noticedDesserts))
        {
            return false;
        }

        noticedDesserts = fresh;
        return !fresh.SequenceEqual(startupDesserts);
    }

    private void Announce(LoadReport report, ReloadPlan plan, int files, int images, IReadOnlyList<string> problems)
    {
        var dessertsWait = DessertsNeedARestart(report);
        if (dessertsWait)
        {
            services.Log.Warning($"{Prefix}: desserts are read when the game starts; restart the game to see the changes to them");
        }

        services.Reporter.LogProblems(report, problems);
        foreach (var packId in plan.HeldPackIds)
        {
            services.Log.Warning($"{Prefix}: {packId} has a problem, so its last good version stays in the game until the files are fixed");
        }

        foreach (var globalId in plan.Missing)
        {
            services.Log.Warning($"{Prefix}: {globalId} is no longer in its pack; it stays in the game until you restart");
        }

        publishReport(report, problems);

        var errors = report.Diagnostics.ErrorCount + problems.Count;
        services.Log.Info($"{Prefix}: {files} file(s), {plan.Changed.Count} item(s) changed, {plan.Added.Count} added, {images} image(s), {errors} error(s)");
        if (errors > 0)
        {
            services.Toast.Bad($"{PluginInfo.ShortName}: {errors} error(s) in your packs. See BepInEx/CaramelContentFramework/{ReportWriter.FileName}");
            return;
        }

        services.Toast.Good(dessertsWait
            ? $"{PluginInfo.ShortName}: {files} file(s) reloaded. Dessert changes need a restart"
            : $"{PluginInfo.ShortName}: {files} file(s) reloaded");
    }

    private static bool IsImage(string path) =>
        ImageExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
}
