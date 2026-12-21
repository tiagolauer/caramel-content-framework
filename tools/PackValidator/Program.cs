using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.IO;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Registry;
using CaramelContentFramework.Core.Versioning;

namespace CaramelContentFramework.PackValidator;

public static class Program
{
    private const int Valid = 0;
    private const int Invalid = 1;
    private const int Usage = 2;

    public static int Main(string[] args)
    {
        if (args.Length != 1 || !Directory.Exists(args[0]))
        {
            Console.Error.WriteLine("usage: ccf-validate <folder with one or more content packs>");
            return Usage;
        }

        var root = Path.GetFullPath(args[0]);
        var version = FrameworkVersion();
        var report = new PackLoader(new PhysicalFileSystem(), version, ContentFileReader.CreateDefault()).Load(root);
        var registry = new ContentRegistry(new SyntheticTypeAllocator());
        var registrationErrors = report.Items
            .Select(registry.Register)
            .Where(result => result.IsFailure)
            .Select(result => result.Error!)
            .ToArray();

        foreach (var diagnostic in report.Diagnostics.All)
        {
            var writer = diagnostic.Severity == DiagnosticSeverity.Error ? Console.Error : Console.Out;
            writer.WriteLine(diagnostic.ToString().Replace(root, ".", StringComparison.OrdinalIgnoreCase));
        }

        foreach (var error in registrationErrors)
        {
            Console.Error.WriteLine($"[Error] {error}");
        }

        var errors = report.Diagnostics.ErrorCount + registrationErrors.Length;
        Console.WriteLine($"Framework {version}: {report.Packs.Count} pack(s), {report.Items.Count} item(s), {report.Rejected.Count} rejected, {errors} error(s), {report.Diagnostics.WarningCount} warning(s)");
        return errors == 0 && report.Rejected.Count == 0 ? Valid : Invalid;
    }

    private static SemanticVersion FrameworkVersion()
    {
        var informational = typeof(PackLoader).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
        return SemanticVersion.Parse(informational).Value;
    }
}
