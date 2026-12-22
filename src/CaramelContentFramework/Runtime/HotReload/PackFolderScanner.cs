using System;
using System.Collections.Generic;
using System.IO;
using CaramelContentFramework.Core.IO;
using CaramelContentFramework.Core.Packs;
using CaramelContentFramework.Core.Reloading;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Runtime.HotReload;

public sealed class PackFolderScanner
{
    private const string AllFiles = "*";

    private readonly string searchRoot;
    private readonly PhysicalFileSystem fileSystem = new();

    public PackFolderScanner(string searchRoot)
    {
        this.searchRoot = searchRoot;
    }

    public Result<FolderSnapshot> Scan()
    {
        try
        {
            var stamps = new Dictionary<string, FileStamp>(StringComparer.OrdinalIgnoreCase);
            foreach (var manifest in fileSystem.FindFiles(searchRoot, PackRules.ManifestFileName, PackRules.MaxDiscoveryDepth))
            {
                foreach (var file in Directory.GetFiles(fileSystem.GetDirectoryName(manifest), AllFiles, SearchOption.AllDirectories))
                {
                    var info = new FileInfo(file);
                    stamps[file] = new FileStamp(info.LastWriteTimeUtc.Ticks, info.Length);
                }
            }

            return Result<FolderSnapshot>.Ok(new FolderSnapshot(stamps));
        }
        catch (IOException exception)
        {
            return Result<FolderSnapshot>.Fail(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result<FolderSnapshot>.Fail(exception.Message);
        }
    }
}
