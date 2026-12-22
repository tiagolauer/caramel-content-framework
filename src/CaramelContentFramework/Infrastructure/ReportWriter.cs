using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Infrastructure;

public sealed class ReportWriter
{
    public const string FileName = "report.txt";

    private readonly string searchRoot;
    private readonly IFrameworkLog log;

    public ReportWriter(string searchRoot, IFrameworkLog log)
    {
        this.searchRoot = searchRoot;
        this.log = log;
    }

    public void LogSummary(LoadReport report, IReadOnlyList<AdapterStatus> adapters, IReadOnlyList<string> registrationErrors)
    {
        foreach (var diagnostic in report.Diagnostics.All)
        {
            var line = Describe(diagnostic);
            switch (diagnostic.Severity)
            {
                case DiagnosticSeverity.Error:
                    log.Error(line);
                    break;
                case DiagnosticSeverity.Warning:
                    log.Warning(line);
                    break;
                default:
                    log.Info(line);
                    break;
            }
        }

        foreach (var error in registrationErrors)
        {
            log.Error(error);
        }

        var failedAdapters = adapters.Count(adapter => adapter.State == AdapterState.Failed);
        log.Info(
            $"{report.Packs.Count} pack(s) loaded, {report.Rejected.Count} not loaded, {report.Items.Count} item(s), {report.Desserts.Count} dessert(s), " +
            $"{report.Localization.EntryCount} translation(s), {report.Diagnostics.ErrorCount} error(s), " +
            $"{report.Diagnostics.WarningCount} warning(s), {failedAdapters} disabled adapter(s)");
    }

    public void LogProblems(LoadReport report, IReadOnlyList<string> registrationErrors)
    {
        foreach (var diagnostic in report.Diagnostics.All.Where(diagnostic => diagnostic.Severity != DiagnosticSeverity.Info))
        {
            var line = Describe(diagnostic);
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                log.Error(line);
                continue;
            }

            log.Warning(line);
        }

        foreach (var error in registrationErrors)
        {
            log.Error(error);
        }
    }

    public Result WriteFile(string directory, LoadReport report, IReadOnlyList<AdapterStatus> adapters, IReadOnlyList<string> registrationErrors)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"{PluginInfo.Name} {PluginInfo.Version}");
        builder.AppendLine($"Generated {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        builder.AppendLine($"Searched {searchRoot}");
        builder.AppendLine();

        builder.AppendLine($"Packs loaded ({report.Packs.Count})");
        foreach (var pack in report.Packs)
        {
            builder.AppendLine($"  {pack.Manifest} by {pack.Manifest.Author}: {pack.Content.Items.Count} item(s), {pack.Content.Desserts.Count} dessert(s), {pack.ErrorCount} error(s), {pack.WarningCount} warning(s)");
        }

        builder.AppendLine();
        builder.AppendLine($"Packs not loaded ({report.Rejected.Count})");
        foreach (var rejected in report.Rejected)
        {
            builder.AppendLine($"  {rejected.Id}: {rejected.Reason} [{Relative(rejected.ManifestFile)}]");
        }

        builder.AppendLine();
        builder.AppendLine("Adapters");
        foreach (var adapter in adapters)
        {
            builder.AppendLine($"  {adapter.Name}: {adapter.State} ({adapter.Detail})");
        }

        builder.AppendLine();
        builder.AppendLine($"Items ({report.Items.Count})");
        foreach (var item in report.Items)
        {
            var traits = new List<string>();
            if (item.Food is not null)
            {
                traits.Add($"food +{item.Food.Energy}");
            }

            if (item.Shop is not null)
            {
                traits.Add($"Kate's shop {item.Shop.Price}g");
            }

            var suffix = traits.Count == 0 ? string.Empty : $" [{string.Join(", ", traits)}]";
            builder.AppendLine($"  {item.Id} \"{item.Name}\"{suffix}");
        }

        builder.AppendLine();
        builder.AppendLine($"Desserts ({report.Desserts.Count})");
        foreach (var dessert in report.Desserts)
        {
            var perk = dessert.Perk is null ? string.Empty : $", {dessert.Perk.Kind} {dessert.Perk.Percent}%";
            builder.AppendLine($"  {dessert.Id} \"{dessert.Name}\" [form {dessert.FormId}, level {dessert.Level}, {dessert.Price}g, +{dessert.Energy}{perk}; in saves: {dessert.KindId}]");
        }

        builder.AppendLine();
        builder.AppendLine($"Problems ({report.Diagnostics.ErrorCount + registrationErrors.Count} error(s), {report.Diagnostics.WarningCount} warning(s))");
        foreach (var diagnostic in report.Diagnostics.All.Where(diagnostic => diagnostic.Severity != DiagnosticSeverity.Info))
        {
            builder.AppendLine($"  {Describe(diagnostic)}");
        }

        foreach (var error in registrationErrors)
        {
            builder.AppendLine($"  [Error] {error}");
        }

        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, FileName), builder.ToString());
            return Result.Ok();
        }
        catch (IOException exception)
        {
            return Result.Fail($"the report could not be written: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result.Fail($"the report could not be written: {exception.Message}");
        }
    }

    private string Describe(Diagnostic diagnostic)
    {
        if (diagnostic.Location is null)
        {
            return $"{diagnostic.Code} {diagnostic.Message}";
        }

        var location = diagnostic.Location with { File = Relative(diagnostic.Location.File) };
        return $"{diagnostic.Code} {diagnostic.Message} ({location})";
    }

    private string Relative(string path) =>
        path.StartsWith(searchRoot, StringComparison.OrdinalIgnoreCase)
            ? path.Substring(searchRoot.Length).TrimStart('\\', '/')
            : path;
}
