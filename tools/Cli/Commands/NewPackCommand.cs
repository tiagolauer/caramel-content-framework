using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CaramelContentFramework.Core;
using CaramelContentFramework.Core.Authoring;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Cli.Commands;

public static class NewPackCommand
{
    public const string Usage = "ccf new-pack <yourname.packname> [--name \"Pack Name\"] [--author \"Your Name\"] [--out <folder>]";

    private const string OptionPrefix = "--";
    private const string NameOption = "--name";
    private const string AuthorOption = "--author";
    private const string OutOption = "--out";

    public static ExitCode Run(string[] args, string currentDirectory, TextWriter output, TextWriter error)
    {
        var parsed = Parse(args);
        if (parsed.IsFailure)
        {
            error.WriteLine(parsed.Error);
            error.WriteLine($"usage: {Usage}");
            return ExitCode.Usage;
        }

        var options = parsed.Value;
        var planned = PackScaffold.Create(new ScaffoldRequest(options.PackId, options.Name, options.Author, FrameworkBuild.Version));
        if (planned.IsFailure)
        {
            error.WriteLine(planned.Error);
            return ExitCode.Failed;
        }

        var plan = planned.Value;
        var target = Path.Combine(Path.GetFullPath(options.OutFolder ?? currentDirectory), plan.FolderName);
        var written = Write(target, plan.Files);
        if (written.IsFailure)
        {
            error.WriteLine(written.Error);
            return ExitCode.Failed;
        }

        output.WriteLine($"Created {plan.PackName} ({options.PackId}) by {plan.Author} in {target}");
        foreach (var file in plan.Files)
        {
            output.WriteLine($"  {file.RelativePath}");
        }

        output.WriteLine();
        output.WriteLine("Next steps");
        output.WriteLine($"  1. The {plan.FolderName} folder has to be inside <game>/BepInEx/plugins. Move it there if it is somewhere else.");
        output.WriteLine($"  2. Start the game and open Kate's shop: {PackScaffold.SampleItemName} is on her shelf.");
        output.WriteLine($"  3. Edit {PackScaffold.ItemsFile} and {PackScaffold.SampleIconFile}. To see changes without restarting, set");
        output.WriteLine($"     {FrameworkIdentity.HotReloadKey} = true under [{FrameworkIdentity.DevSection}] in BepInEx/config/{FrameworkIdentity.ConfigFileName}");
        output.WriteLine($"  4. Check the pack at any time: ccf validate \"{target}\"");
        return ExitCode.Ok;
    }

    private static Result Write(string target, IReadOnlyList<ScaffoldFile> files)
    {
        try
        {
            if (Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any())
            {
                return Result.Fail($"{target} already exists and is not empty; choose another {NameOption} or {OutOption}");
            }

            foreach (var file in files)
            {
                var path = Path.Combine(target, file.RelativePath.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, file.Content);
            }

            return Result.Ok();
        }
        catch (IOException exception)
        {
            return Result.Fail($"the pack could not be written to {target}: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result.Fail($"no permission to write to {target}: {exception.Message}");
        }
    }

    private static Result<Options> Parse(string[] args)
    {
        string? packId = null;
        string? name = null;
        string? author = null;
        string? outFolder = null;
        for (var index = 0; index < args.Length; index++)
        {
            var argument = args[index];
            if (!argument.StartsWith(OptionPrefix, StringComparison.Ordinal))
            {
                if (packId is not null)
                {
                    return Result<Options>.Fail($"unexpected argument \"{argument}\"; put names with spaces in quotes");
                }

                packId = argument;
                continue;
            }

            if (index + 1 >= args.Length)
            {
                return Result<Options>.Fail($"{argument} needs a value");
            }

            var value = args[++index];
            switch (argument)
            {
                case NameOption:
                    name = value;
                    break;
                case AuthorOption:
                    author = value;
                    break;
                case OutOption:
                    outFolder = value;
                    break;
                default:
                    return Result<Options>.Fail($"unknown option {argument}");
            }
        }

        return packId is null
            ? Result<Options>.Fail("the pack id is missing, for example yourname.cozydrinks")
            : Result<Options>.Ok(new Options(packId, name, author, outFolder));
    }

    private sealed record Options(string PackId, string? Name, string? Author, string? OutFolder);
}
