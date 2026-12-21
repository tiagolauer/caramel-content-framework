using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.IO;

public sealed class PhysicalFileSystem : IPackFileSystem
{
    public bool FileExists(string path) => File.Exists(path);

    public bool DirectoryExists(string path) => Directory.Exists(path);

    public Result<string> ReadAllText(string path)
    {
        try
        {
            return Result<string>.Ok(File.ReadAllText(path));
        }
        catch (IOException exception)
        {
            return Result<string>.Fail($"cannot read {path}: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result<string>.Fail($"no permission to read {path}: {exception.Message}");
        }
    }

    public IReadOnlyList<string> FindFiles(string directory, string pattern, int maxDepth)
    {
        var found = new List<string>();
        Walk(directory, pattern, maxDepth, found);
        return found;
    }

    public string Combine(string directory, string relativePath) =>
        Path.Combine(directory, relativePath.Replace('/', Path.DirectorySeparatorChar));

    public string GetDirectoryName(string path) => Path.GetDirectoryName(path) ?? path;

    public string GetFileNameWithoutExtension(string path) => Path.GetFileNameWithoutExtension(path);

    public string GetFullPath(string path) => Path.GetFullPath(path);

    private static void Walk(string directory, string pattern, int depthLeft, List<string> found)
    {
        if (!Directory.Exists(directory))
        {
            return;
        }

        found.AddRange(Directory.GetFiles(directory, pattern).OrderBy(path => path, StringComparer.Ordinal));
        if (depthLeft <= 0)
        {
            return;
        }

        foreach (var child in Directory.GetDirectories(directory).OrderBy(path => path, StringComparer.Ordinal))
        {
            Walk(child, pattern, depthLeft - 1, found);
        }
    }
}
