namespace CaramelContentFramework.Core.Hashing;

public static class Fnv1a
{
    private const uint Offset = 2166136261;
    private const uint Prime = 16777619;

    public static uint Hash32(string value)
    {
        var hash = Offset;
        foreach (var character in value)
        {
            hash ^= character;
            hash *= Prime;
        }

        return hash;
    }
}
