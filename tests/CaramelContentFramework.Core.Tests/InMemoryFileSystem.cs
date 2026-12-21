using CaramelContentFramework.Core.IO;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.Tests;

public sealed class InMemoryFileSystem : IPackFileSystem
{
    private const char Separator = '/';

    private readonly Dictionary<string, string> files = new(StringComparer.Ordinal);

    public InMemoryFileSystem With(string path, string content)
    {
        files[Normalize(path)] = content;
        return this;
    }

    public bool FileExists(string path) => files.ContainsKey(Normalize(path));

    public bool DirectoryExists(string path)
    {
        var prefix = Normalize(path).TrimEnd(Separator) + Separator;
        return files.Keys.Any(file => file.StartsWith(prefix, StringComparison.Ordinal));
    }

    public Result<string> ReadAllText(string path) =>
        files.TryGetValue(Normalize(path), out var content)
            ? Result<string>.Ok(content)
            : Result<string>.Fail($"{path} does not exist");

    public IReadOnlyList<string> FindFiles(string directory, string pattern, int maxDepth)
    {
        var root = Normalize(directory).TrimEnd(Separator) + Separator;
        var suffix = pattern.StartsWith('*') ? pattern.Substring(1) : null;
        return files.Keys
            .Where(file => file.StartsWith(root, StringComparison.Ordinal))
            .Where(file => file.Substring(root.Length).Count(character => character == Separator) <= maxDepth)
            .Where(file => suffix is null ? file.EndsWith(Separator + pattern, StringComparison.Ordinal) || file == root + pattern : file.EndsWith(suffix, StringComparison.Ordinal))
            .OrderBy(file => file, StringComparer.Ordinal)
            .ToArray();
    }

    public string Combine(string directory, string relativePath) =>
        Normalize(directory).TrimEnd(Separator) + Separator + Normalize(relativePath).TrimStart(Separator);

    public string GetDirectoryName(string path)
    {
        var normalized = Normalize(path);
        var index = normalized.LastIndexOf(Separator);
        return index <= 0 ? normalized : normalized.Substring(0, index);
    }

    public string GetFileNameWithoutExtension(string path) => Path.GetFileNameWithoutExtension(Normalize(path));

    public string GetFullPath(string path)
    {
        var parts = new List<string>();
        foreach (var segment in Normalize(path).Split(Separator))
        {
            if (segment == "..")
            {
                if (parts.Count > 1)
                {
                    parts.RemoveAt(parts.Count - 1);
                }

                continue;
            }

            if (segment != ".")
            {
                parts.Add(segment);
            }
        }

        return string.Join(Separator, parts);
    }

    private static string Normalize(string path) => path.Replace('\\', Separator);
}
