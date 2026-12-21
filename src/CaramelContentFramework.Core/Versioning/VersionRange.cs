using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.Versioning;

public sealed class VersionRange
{
    private const string AnyToken = "*";

    private readonly IReadOnlyList<Comparator> comparators;

    private VersionRange(string text, IReadOnlyList<Comparator> comparators)
    {
        Text = text;
        this.comparators = comparators;
    }

    public static VersionRange Any { get; } = new(AnyToken, Array.Empty<Comparator>());

    public string Text { get; }

    public static Result<VersionRange> Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Trim() == AnyToken)
        {
            return Result<VersionRange>.Ok(Any);
        }

        var parsed = new List<Comparator>();
        foreach (var token in text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var comparator = ParseToken(token);
            if (comparator.IsFailure)
            {
                return Result<VersionRange>.Fail($"\"{text}\" is not a valid version range: {comparator.Error}");
            }

            parsed.AddRange(comparator.Value);
        }

        return Result<VersionRange>.Ok(new VersionRange(text.Trim(), parsed));
    }

    public bool IsSatisfiedBy(SemanticVersion version) => comparators.All(comparator => comparator.Matches(version));

    public override string ToString() => Text;

    private static Result<IReadOnlyList<Comparator>> ParseToken(string token)
    {
        var operators = new[] { ">=", "<=", ">", "<", "=", "^", "~" };
        var symbol = operators.FirstOrDefault(candidate => token.StartsWith(candidate, StringComparison.Ordinal)) ?? string.Empty;
        var version = SemanticVersion.Parse(token.Substring(symbol.Length));
        if (version.IsFailure)
        {
            return Result<IReadOnlyList<Comparator>>.Fail(version.Error!);
        }

        var value = version.Value;
        IReadOnlyList<Comparator> result = symbol switch
        {
            ">=" or "" => new[] { new Comparator(ComparatorKind.AtLeast, value) },
            ">" => new[] { new Comparator(ComparatorKind.Above, value) },
            "<=" => new[] { new Comparator(ComparatorKind.AtMost, value) },
            "<" => new[] { new Comparator(ComparatorKind.Below, value) },
            "=" => new[] { new Comparator(ComparatorKind.Exactly, value) },
            "^" => new[] { new Comparator(ComparatorKind.AtLeast, value), new Comparator(ComparatorKind.Below, NextCompatible(value)) },
            _ => new[] { new Comparator(ComparatorKind.AtLeast, value), new Comparator(ComparatorKind.Below, new SemanticVersion(value.Major, value.Minor + 1, 0)) }
        };
        return Result<IReadOnlyList<Comparator>>.Ok(result);
    }

    private static SemanticVersion NextCompatible(SemanticVersion version) =>
        version.Major > 0
            ? new SemanticVersion(version.Major + 1, 0, 0)
            : new SemanticVersion(0, version.Minor + 1, 0);

    private enum ComparatorKind
    {
        AtLeast,
        Above,
        AtMost,
        Below,
        Exactly
    }

    private sealed class Comparator
    {
        private readonly ComparatorKind kind;
        private readonly SemanticVersion version;

        public Comparator(ComparatorKind kind, SemanticVersion version)
        {
            this.kind = kind;
            this.version = version;
        }

        public bool Matches(SemanticVersion candidate) => kind switch
        {
            ComparatorKind.AtLeast => candidate >= version,
            ComparatorKind.Above => candidate > version,
            ComparatorKind.AtMost => candidate <= version,
            ComparatorKind.Below => candidate < version,
            _ => candidate.Equals(version)
        };
    }
}
