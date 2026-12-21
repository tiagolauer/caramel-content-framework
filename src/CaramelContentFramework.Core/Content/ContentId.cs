using System;
using CaramelContentFramework.Core.Packs;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.Content;

public readonly struct ContentId : IEquatable<ContentId>
{
    public const string Prefix = "ccf:";
    private const char Separator = '/';

    public ContentId(string packId, string localId)
    {
        PackId = packId;
        LocalId = localId;
    }

    public string PackId { get; }

    public string LocalId { get; }

    public string Global => $"{Prefix}{PackId}{Separator}{LocalId}";

    public static bool IsFrameworkId(string? value) =>
        value is not null && value.StartsWith(Prefix, StringComparison.Ordinal);

    public static Result<ContentId> Create(string packId, string localId)
    {
        if (packId is null || !PackRules.PackIdPattern.IsMatch(packId))
        {
            return Result<ContentId>.Fail($"\"{packId}\" is not a valid pack id ({PackRules.PackIdHint})");
        }

        if (localId is null || !PackRules.LocalIdPattern.IsMatch(localId))
        {
            return Result<ContentId>.Fail($"\"{localId}\" is not a valid content id ({PackRules.LocalIdHint})");
        }

        return Result<ContentId>.Ok(new ContentId(packId, localId));
    }

    public static Result<ContentId> ParseGlobal(string value)
    {
        if (!IsFrameworkId(value))
        {
            return Result<ContentId>.Fail($"\"{value}\" does not start with '{Prefix}'");
        }

        var body = value.Substring(Prefix.Length);
        var separator = body.IndexOf(Separator);
        if (separator <= 0 || separator == body.Length - 1)
        {
            return Result<ContentId>.Fail($"\"{value}\" is not in the form '{Prefix}pack.id{Separator}item_id'");
        }

        return Create(body.Substring(0, separator), body.Substring(separator + 1));
    }

    public bool Equals(ContentId other) =>
        string.Equals(PackId, other.PackId, StringComparison.Ordinal) &&
        string.Equals(LocalId, other.LocalId, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is ContentId other && Equals(other);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Global);

    public override string ToString() => Global;
}
