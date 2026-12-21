using CaramelContentFramework.Core.Versioning;
using Xunit;

namespace CaramelContentFramework.Core.Tests;

public sealed class VersioningTests
{
    [Theory]
    [InlineData("1.2.3", "1.2.4", -1)]
    [InlineData("1.10.0", "1.9.9", 1)]
    [InlineData("1.0.0-beta", "1.0.0", -1)]
    [InlineData("1.0.0-alpha.2", "1.0.0-alpha.10", -1)]
    [InlineData("1.0.0-alpha", "1.0.0-alpha.1", -1)]
    [InlineData("v2.0", "2.0.0", 0)]
    [InlineData("1.0.0+build.5", "1.0.0", 0)]
    public void ComparesLikeSemanticVersioning(string left, string right, int expected)
    {
        var comparison = SemanticVersion.Parse(left).Value.CompareTo(SemanticVersion.Parse(right).Value);

        Assert.Equal(expected, Math.Sign(comparison));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1.2.3.4")]
    [InlineData("a.b")]
    [InlineData("1.0.0-")]
    public void RejectsInvalidVersions(string text)
    {
        Assert.True(SemanticVersion.Parse(text).IsFailure);
    }

    [Theory]
    [InlineData("*", "9.9.9", true)]
    [InlineData("1.2.0", "1.2.0", true)]
    [InlineData("1.2.0", "1.5.0", true)]
    [InlineData("1.2.0", "1.1.9", false)]
    [InlineData("^1.2.0", "1.9.0", true)]
    [InlineData("^1.2.0", "2.0.0", false)]
    [InlineData("^0.2.0", "0.3.0", false)]
    [InlineData("~1.2.0", "1.2.9", true)]
    [InlineData("~1.2.0", "1.3.0", false)]
    [InlineData(">=1.0.0 <2.0.0", "1.4.0", true)]
    [InlineData(">=1.0.0 <2.0.0", "2.0.0", false)]
    [InlineData("=1.0.0", "1.0.1", false)]
    public void MatchesRanges(string range, string version, bool expected)
    {
        var parsed = VersionRange.Parse(range).Value;

        Assert.Equal(expected, parsed.IsSatisfiedBy(SemanticVersion.Parse(version).Value));
    }

    [Fact]
    public void RejectsInvalidRanges()
    {
        Assert.True(VersionRange.Parse(">=banana").IsFailure);
    }
}
