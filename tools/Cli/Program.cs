using System;
using System.IO;
using System.Linq;
using CaramelContentFramework.Cli.Commands;

namespace CaramelContentFramework.Cli;

public enum ExitCode
{
    Ok = 0,
    Failed = 1,
    Usage = 2
}

public static class Program
{
    private const string NewPackName = "new-pack";
    private const string ValidateName = "validate";

    private static readonly string[] VersionFlags = { "--version", "-v", "version" };
    private static readonly string[] HelpFlags = { "--help", "-h", "help" };

    public static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage(Console.Error);
            return (int)ExitCode.Usage;
        }

        var command = args[0];
        var rest = args.Skip(1).ToArray();
        if (command == NewPackName)
        {
            return (int)NewPackCommand.Run(rest, Directory.GetCurrentDirectory(), Console.Out, Console.Error);
        }

        if (command == ValidateName)
        {
            return (int)ValidateCommand.Run(rest, Console.Out, Console.Error);
        }

        if (VersionFlags.Contains(command))
        {
            Console.Out.WriteLine($"ccf {FrameworkBuild.Version}");
            return (int)ExitCode.Ok;
        }

        if (HelpFlags.Contains(command))
        {
            PrintUsage(Console.Out);
            return (int)ExitCode.Ok;
        }

        Console.Error.WriteLine($"unknown command \"{command}\"");
        PrintUsage(Console.Error);
        return (int)ExitCode.Usage;
    }

    private static void PrintUsage(TextWriter writer)
    {
        writer.WriteLine($"ccf {FrameworkBuild.Version}: tools for Caramel Content Framework pack authors");
        writer.WriteLine();
        writer.WriteLine($"  {NewPackCommand.Usage}");
        writer.WriteLine("      Creates a pack that is ready to edit: manifest, one item, its icon and a translation.");
        writer.WriteLine($"  {ValidateCommand.Usage}");
        writer.WriteLine("      Checks one pack, or every pack in a folder, without opening the game.");
        writer.WriteLine("  ccf --version");
    }
}
