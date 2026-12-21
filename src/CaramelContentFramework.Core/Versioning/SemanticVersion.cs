using System;
using System.Globalization;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.Versioning;

public sealed class SemanticVersion : IComparable<SemanticVersion>, IEquatable<SemanticVersion>
{
    private const char PreReleaseSeparator = '-';
    private const char BuildSeparator = '+';
    private const int MaxParts = 3;

    public SemanticVersion(int major, int minor, int patch, string preRelease = "")
    {
        if (major < 0 || minor < 0 || patch < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(major), "Version numbers cannot be negative.");
        }

        Major = major;
        Minor = minor;
        Patch = patch;
        PreRelease = preRelease ?? string.Empty;
    }

    public int Major { get; }

    public int Minor { get; }

    public int Patch { get; }

    public string PreRelease { get; }

    public bool IsPreRelease => PreRelease.Length > 0;

    public static Result<SemanticVersion> Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Result<SemanticVersion>.Fail("a version cannot be empty");
        }

        var value = text.Trim();
        if (value.StartsWith("v", StringComparison.OrdinalIgnoreCase))
        {
            value = value.Substring(1);
        }

        var buildIndex = value.IndexOf(BuildSeparator);
        if (buildIndex >= 0)
        {
            value = value.Substring(0, buildIndex);
        }

        var preRelease = string.Empty;
        var preIndex = value.IndexOf(PreReleaseSeparator);
        if (preIndex >= 0)
        {
            preRelease = value.Substring(preIndex + 1);
            value = value.Substring(0, preIndex);
            if (preRelease.Length == 0)
            {
                return Result<SemanticVersion>.Fail($"\"{text}\" has an empty pre-release label");
            }
        }

        var parts = value.Split('.');
        if (parts.Length == 0 || parts.Length > MaxParts)
        {
            return Result<SemanticVersion>.Fail($"\"{text}\" is not a version like 1.2.3");
        }

        var numbers = new int[MaxParts];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]))
            {
                return Result<SemanticVersion>.Fail($"\"{text}\" is not a version like 1.2.3");
            }
        }

        return Result<SemanticVersion>.Ok(new SemanticVersion(numbers[0], numbers[1], numbers[2], preRelease));
    }

    public int CompareTo(SemanticVersion? other)
    {
        if (other is null)
        {
            return 1;
        }

        var byNumber = Major != other.Major ? Major.CompareTo(other.Major)
            : Minor != other.Minor ? Minor.CompareTo(other.Minor)
            : Patch.CompareTo(other.Patch);
        if (byNumber != 0)
        {
            return byNumber;
        }

        return ComparePreRelease(PreRelease, other.PreRelease);
    }

    public bool Equals(SemanticVersion? other) => other is not null && CompareTo(other) == 0;

    public override bool Equals(object? obj) => obj is SemanticVersion other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch, PreRelease);

    public override string ToString() =>
        IsPreRelease ? $"{Major}.{Minor}.{Patch}-{PreRelease}" : $"{Major}.{Minor}.{Patch}";

    public static bool operator <(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) < 0;

    public static bool operator >(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) > 0;

    public static bool operator <=(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) <= 0;

    public static bool operator >=(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) >= 0;

    private static int ComparePreRelease(string left, string right)
    {
        if (left.Length == 0 || right.Length == 0)
        {
            return right.Length.CompareTo(left.Length);
        }

        var leftParts = left.Split('.');
        var rightParts = right.Split('.');
        var shared = Math.Min(leftParts.Length, rightParts.Length);
        for (var i = 0; i < shared; i++)
        {
            var comparison = CompareIdentifier(leftParts[i], rightParts[i]);
            if (comparison != 0)
            {
                return comparison;
            }
        }

        return leftParts.Length.CompareTo(rightParts.Length);
    }

    private static int CompareIdentifier(string left, string right)
    {
        var leftIsNumber = int.TryParse(left, NumberStyles.None, CultureInfo.InvariantCulture, out var leftNumber);
        var rightIsNumber = int.TryParse(right, NumberStyles.None, CultureInfo.InvariantCulture, out var rightNumber);
        if (leftIsNumber && rightIsNumber)
        {
            return leftNumber.CompareTo(rightNumber);
        }

        if (leftIsNumber != rightIsNumber)
        {
            return leftIsNumber ? -1 : 1;
        }

        return string.CompareOrdinal(left, right);
    }
}
