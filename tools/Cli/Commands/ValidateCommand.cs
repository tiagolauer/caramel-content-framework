using System;
using System.IO;
using System.Linq;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.IO;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Registry;

namespace CaramelContentFramework.Cli.Commands;

public static class ValidateCommand
{
    public const string Usage = "ccf validate <folder with one or more content packs>";

    public static ExitCode Run(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Length != 1 || !Directory.Exists(args[0]))
        {
            error.WriteLine($"usage: {Usage}");
            return ExitCode.Usage;
        }

        var root = Path.GetFullPath(args[0]);
        var version = FrameworkBuild.Version;
        var report = new PackLoader(new PhysicalFileSystem(), version, ContentFileReader.CreateDefault()).Load(root);
        var registry = new ContentRegistry(new SyntheticTypeAllocator());
        var registrationErrors = report.Items
            .Select(registry.Register)
            .Where(result => result.IsFailure)
            .Select(result => result.Error!)
            .ToArray();

        foreach (var diagnostic in report.Diagnostics.All)
        {
            var writer = diagnostic.Severity == DiagnosticSeverity.Error ? error : output;
            writer.WriteLine(diagnostic.ToString().Replace(root, ".", StringComparison.OrdinalIgnoreCase));
        }

        foreach (var registrationError in registrationErrors)
        {
            error.WriteLine($"[Error] {registrationError}");
        }

        var errors = report.Diagnostics.ErrorCount + registrationErrors.Length;
        output.WriteLine($"Framework {version}: {report.Packs.Count} pack(s), {report.Items.Count} item(s), {report.Desserts.Count} dessert(s), {report.Rejected.Count} rejected, {errors} error(s), {report.Diagnostics.WarningCount} warning(s)");
        return errors == 0 && report.Rejected.Count == 0 ? ExitCode.Ok : ExitCode.Failed;
    }
}
