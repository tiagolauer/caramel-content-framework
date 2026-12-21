using System;
using CaramelContentFramework.Core.IO;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.Packs;

public static class PackPath
{
    public static Result<string> Resolve(IPackFileSystem fileSystem, string packRoot, string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return Result<string>.Fail("the path is empty");
        }

        var normalized = relativePath.Replace('\\', '/');
        if (normalized.StartsWith("/", StringComparison.Ordinal) || normalized.Contains(":"))
        {
            return Result<string>.Fail($"\"{relativePath}\" must be relative to the pack folder");
        }

        foreach (var segment in normalized.Split('/'))
        {
            if (segment == "..")
            {
                return Result<string>.Fail($"\"{relativePath}\" cannot leave the pack folder");
            }
        }

        var root = fileSystem.GetFullPath(packRoot);
        var full = fileSystem.GetFullPath(fileSystem.Combine(root, normalized));
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase)
            ? Result<string>.Ok(full)
            : Result<string>.Fail($"\"{relativePath}\" cannot leave the pack folder");
    }
}
