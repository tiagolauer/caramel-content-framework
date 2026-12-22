using CaramelContentFramework.Core.Hashing;
using CaramelContentFramework.Core.Registry;
using Xunit;

namespace CaramelContentFramework.Core.Tests;

public sealed class HashingTests
{
    [Theory]
    [InlineData("", 0x811c9dc5)]
    [InlineData("a", 0xe40c292c)]
    [InlineData("foobar", 0xbf9cf968)]
    public void MatchesThePublishedFnv1aValues(string text, uint expected)
    {
        Assert.Equal(expected, Fnv1a.Hash32(text));
    }

    [Fact]
    public void TheTypeAllocatorKeepsItsHash()
    {
        Assert.Equal(Fnv1a.Hash32("ccf:tester.snacks/cookie"), SyntheticTypeAllocator.Hash("ccf:tester.snacks/cookie"));
    }
}
