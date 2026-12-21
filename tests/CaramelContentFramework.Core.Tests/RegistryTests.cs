using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Registry;
using Xunit;

namespace CaramelContentFramework.Core.Tests;

public sealed class RegistryTests
{
    private static ItemDefinition Item(string localId) =>
        new(new ContentId("tester.snacks", localId), "Name", string.Empty, "icon.png", 99, ItemCategoryKind.Resources, null, null);

    [Fact]
    public void AllocatesStableValuesInsideTheSyntheticRange()
    {
        var first = new SyntheticTypeAllocator().Allocate("ccf:tester.snacks/cookie");
        var second = new SyntheticTypeAllocator().Allocate("ccf:tester.snacks/cookie");

        Assert.Equal(first, second);
        Assert.InRange(first, SyntheticTypeAllocator.DefaultBase, SyntheticTypeAllocator.DefaultBase + SyntheticTypeAllocator.DefaultSpan - 1);
    }

    [Fact]
    public void ResolvesCollisionsWithoutReusingValues()
    {
        var allocator = new SyntheticTypeAllocator(1000, 3);

        var values = new[] { "a", "b", "c" }.Select(allocator.Allocate).ToArray();

        Assert.Equal(3, values.Distinct().Count());
        Assert.Throws<InvalidOperationException>(() => allocator.Allocate("d"));
    }

    [Fact]
    public void FindsItemsByIdAndType()
    {
        var registry = new ContentRegistry(new SyntheticTypeAllocator());

        var registered = registry.Register(Item("cookie")).Value;

        Assert.True(registry.TryGet("ccf:tester.snacks/cookie", out var byId));
        Assert.True(registry.TryGet(registered.TypeValue, out var byType));
        Assert.Same(byId, byType);
        Assert.True(registry.IsSyntheticType(registered.TypeValue));
        Assert.False(registry.IsSyntheticType(42));
    }

    [Fact]
    public void RefusesDuplicateRegistration()
    {
        var registry = new ContentRegistry(new SyntheticTypeAllocator());
        registry.Register(Item("cookie"));

        Assert.True(registry.Register(Item("cookie")).IsFailure);
    }

    [Theory]
    [InlineData("ccf:tester.snacks/cookie", true)]
    [InlineData("ccf:tester.snacks", false)]
    [InlineData("ccf:Bad/cookie", false)]
    [InlineData("wood", false)]
    public void ParsesGlobalIds(string value, bool valid)
    {
        Assert.Equal(valid, ContentId.ParseGlobal(value).IsSuccess);
    }

    [Fact]
    public void ValidatorListsEveryProblem()
    {
        var item = new ItemDefinition(new ContentId("bad", "Bad"), "", string.Empty, "missing.png", 0, ItemCategoryKind.Resources, new FoodComponent(0, null), new ShopComponent(0, 1, 1, ShopCategoryKind.Other));

        var result = ItemDefinitionValidator.Validate(item, _ => false);

        Assert.True(result.IsFailure);
        foreach (var expected in new[] { "pack id", "item id", "name", "icon", "maxStack", "energy", "price" })
        {
            Assert.Contains(expected, result.Error);
        }
    }
}
