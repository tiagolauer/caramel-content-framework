using System;
using System.Collections.Generic;
using System.Linq;

namespace CaramelContentFramework.Core.Reloading;

public readonly struct FileStamp : IEquatable<FileStamp>
{
    public static readonly FileStamp Unreadable = new(-1, -1);

    public FileStamp(long writeTicks, long length)
    {
        WriteTicks = writeTicks;
        Length = length;
    }

    public long WriteTicks { get; }

    public long Length { get; }

    public bool Equals(FileStamp other) => WriteTicks == other.WriteTicks && Length == other.Length;

    public override bool Equals(object? obj) => obj is FileStamp other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(WriteTicks, Length);
}

public sealed record FolderChange(IReadOnlyList<string> ChangedFiles, IReadOnlyList<string> RemovedFiles)
{
    public bool IsEmpty => ChangedFiles.Count == 0 && RemovedFiles.Count == 0;
}

public sealed class FolderSnapshot
{
    public static readonly FolderSnapshot Empty = new(new Dictionary<string, FileStamp>());

    private readonly Dictionary<string, FileStamp> stamps = new(StringComparer.OrdinalIgnoreCase);

    public FolderSnapshot(IReadOnlyDictionary<string, FileStamp> files)
    {
        foreach (var pair in files)
        {
            stamps[pair.Key] = pair.Value;
        }
    }

    public int FileCount => stamps.Count;

    public FolderChange ChangesSince(FolderSnapshot older)
    {
        var changed = stamps
            .Where(pair => !older.stamps.TryGetValue(pair.Key, out var before) || !before.Equals(pair.Value))
            .Select(pair => pair.Key)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var removed = older.stamps.Keys
            .Where(path => !stamps.ContainsKey(path))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return new FolderChange(changed, removed);
    }
}
