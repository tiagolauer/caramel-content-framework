using System.Text.RegularExpressions;
using CaramelContentFramework.Core.Hashing;

namespace CaramelContentFramework.Core.Content;

public static class DessertKindId
{
    public const string Prefix = "ccf_";

    private const char PartSeparator = '_';
    private const char HashInputSeparator = '/';
    private const int HashLength = 8;

    public static readonly Regex Pattern = new(
        "^ccf_[0-9a-f]{8}_[a-z0-9][a-z0-9_]{0,47}$",
        RegexOptions.CultureInvariant);

    public static string For(ContentId id)
    {
        var hash = Fnv1a.Hash32($"{id.PackId}{HashInputSeparator}{id.LocalId}");
        return $"{Prefix}{hash:x8}{PartSeparator}{id.LocalId}";
    }

    public static bool IsValid(string? kindId) => kindId is not null && Pattern.IsMatch(kindId);

    public static string LocalIdOf(string kindId) => kindId.Substring(Prefix.Length + HashLength + 1);
}
