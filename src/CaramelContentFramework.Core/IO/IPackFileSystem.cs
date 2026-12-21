using System.Collections.Generic;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.IO;

public interface IPackFileSystem
{
    bool FileExists(string path);

    bool DirectoryExists(string path);

    Result<string> ReadAllText(string path);

    IReadOnlyList<string> FindFiles(string directory, string pattern, int maxDepth);

    string Combine(string directory, string relativePath);

    string GetDirectoryName(string path);

    string GetFileNameWithoutExtension(string path);

    string GetFullPath(string path);
}
