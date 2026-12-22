namespace CaramelContentFramework.Core.Tests;

public static class PackFixtures
{
    public const string Root = "C:/Game/BepInEx/plugins";

    public static string Manifest(string id, string version = "1.0.0", string dependencies = "[]", string extra = "") =>
        $$"""
        {
          "format": 1,
          "id": "{{id}}",
          "name": "Pack {{id}}",
          "version": "{{version}}",
          "author": "Tester",
          "dependencies": {{dependencies}}{{extra}}
        }
        """;

    public static string Items(string body) => $$"""{ "items": [ {{body}} ] }""";

    public static string Desserts(string body) => $$"""{ "desserts": [ {{body}} ] }""";

    public const string Cookie = """
        {
          "id": "cookie",
          "name": "Matcha Cookie",
          "description": "Green and sweet.",
          "icon": "assets/cookie.png",
          "food": { "energy": 30 },
          "shop": { "price": 12, "category": "baking" }
        }
        """;

    public static InMemoryFileSystem PackWith(string folder, string manifest, params (string Path, string Content)[] files)
    {
        var fileSystem = new InMemoryFileSystem().With($"{Root}/{folder}/ccf-pack.json", manifest);
        foreach (var (path, content) in files)
        {
            fileSystem.With($"{Root}/{folder}/{path}", content);
        }

        return fileSystem;
    }
}
