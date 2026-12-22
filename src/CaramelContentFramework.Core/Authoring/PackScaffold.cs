using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Json;
using CaramelContentFramework.Core.Packs;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Core.Versioning;

namespace CaramelContentFramework.Core.Authoring;

public sealed record ScaffoldRequest(string PackId, string? Name, string? Author, SemanticVersion FrameworkVersion);

public sealed record ScaffoldFile(string RelativePath, byte[] Content);

public sealed record PackScaffoldPlan(string FolderName, string PackName, string Author, IReadOnlyList<ScaffoldFile> Files);

public static class PackScaffold
{
    public const string SampleItemId = "caramel_candy";
    public const string SampleItemName = "Caramel Candy";
    public const string ItemsFile = "content/items.json";
    public const string SampleTranslationFile = "i18n/pt.json";
    public const string SampleIconFile = "assets/caramel_candy.png";

    private const string IconResource = "ccf.template.caramel_candy.png";
    private const string InitialPackVersion = "1.0.0";
    private const string PackDescription = "A content pack made with Caramel Content Framework.";
    private const string SampleDescription = "A soft caramel in a paper wrapper. Select it on the hotbar and press E to eat it: +10 energy.";
    private const string SampleNameInPortuguese = "Bala de Caramelo";
    private const string SampleDescriptionInPortuguese = "Um caramelo macio embrulhado em papel. Selecione na barra e aperte E para comer: +10 de energia.";
    private const string SampleShopCategory = "other";
    private const int SampleEnergy = 10;
    private const int SamplePrice = 5;
    private const int SampleDailyStock = 10;
    private const int MaxPackNameLength = 64;
    private const char IdSeparator = '.';

    private static readonly char[] WordSeparators = { '-', '_', ' ' };
    private static readonly UTF8Encoding Utf8 = new(false);

    public static Result<PackScaffoldPlan> Create(ScaffoldRequest request)
    {
        var packId = (request.PackId ?? string.Empty).Trim();
        if (!PackRules.PackIdPattern.IsMatch(packId))
        {
            return Result<PackScaffoldPlan>.Fail($"\"{packId}\" is not a valid pack id ({PackRules.PackIdHint}); for example yourname.cozydrinks");
        }

        var segments = packId.Split(IdSeparator);
        var name = string.IsNullOrWhiteSpace(request.Name) ? TitleCase(segments[segments.Length - 1]) : request.Name!.Trim();
        if (name.Length > MaxPackNameLength)
        {
            return Result<PackScaffoldPlan>.Fail($"the pack name has {name.Length} characters; the limit is {MaxPackNameLength}");
        }

        var folderName = FolderNameFor(name);
        if (folderName.Length == 0)
        {
            return Result<PackScaffoldPlan>.Fail($"the pack name \"{name}\" has no letters or digits to name its folder");
        }

        var icon = ReadIcon();
        if (icon.IsFailure)
        {
            return Result<PackScaffoldPlan>.Fail(icon.Error!);
        }

        var author = string.IsNullOrWhiteSpace(request.Author) ? segments[0] : request.Author!.Trim();
        var files = new[]
        {
            new ScaffoldFile(PackRules.ManifestFileName, Encode(Manifest(packId, name, author, request.FrameworkVersion))),
            new ScaffoldFile(ItemsFile, Encode(Items())),
            new ScaffoldFile(SampleTranslationFile, Encode(PortugueseTexts())),
            new ScaffoldFile(SampleIconFile, icon.Value)
        };
        return Result<PackScaffoldPlan>.Ok(new PackScaffoldPlan(folderName, name, author, files));
    }

    private static JsonObject Manifest(string packId, string name, string author, SemanticVersion frameworkVersion) =>
        new JsonObject()
            .With("format", Integer(PackRules.CurrentFormat))
            .With("id", new JsonString(packId))
            .With("name", new JsonString(name))
            .With("version", new JsonString(InitialPackVersion))
            .With("author", new JsonString(author))
            .With("description", new JsonString(PackDescription))
            .With("framework", new JsonString($"^{frameworkVersion.Major}.{frameworkVersion.Minor}.0"));

    private static JsonObject Items() =>
        new JsonObject().With("items", new JsonArray().Add(
            new JsonObject()
                .With("id", new JsonString(SampleItemId))
                .With("name", new JsonString(SampleItemName))
                .With("description", new JsonString(SampleDescription))
                .With("icon", new JsonString(SampleIconFile))
                .With("maxStack", Integer(ItemLimits.DefaultStack))
                .With("food", new JsonObject().With("energy", Integer(SampleEnergy)))
                .With("shop", new JsonObject()
                    .With("price", Integer(SamplePrice))
                    .With("dailyStock", Integer(SampleDailyStock))
                    .With("category", new JsonString(SampleShopCategory)))));

    private static JsonObject PortugueseTexts() =>
        new JsonObject()
            .With(SampleItemName, new JsonString(SampleNameInPortuguese))
            .With(SampleDescription, new JsonString(SampleDescriptionInPortuguese));

    private static JsonNumber Integer(int value) => new(value, true);

    private static byte[] Encode(JsonNode node) => Utf8.GetBytes(JsonWriter.Write(node));

    private static string TitleCase(string text) =>
        string.Join(" ", Words(text).Select(Capitalize));

    private static string FolderNameFor(string name) =>
        string.Concat(Words(name).Select(word => Capitalize(new string(word.Where(char.IsLetterOrDigit).ToArray()))));

    private static IEnumerable<string> Words(string text) =>
        text.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries);

    private static string Capitalize(string word) =>
        word.Length == 0 ? word : char.ToUpper(word[0], CultureInfo.InvariantCulture) + word.Substring(1);

    private static Result<byte[]> ReadIcon()
    {
        using var stream = typeof(PackScaffold).Assembly.GetManifestResourceStream(IconResource);
        if (stream is null)
        {
            return Result<byte[]>.Fail($"the sample icon {IconResource} is missing from this build");
        }

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return Result<byte[]>.Ok(buffer.ToArray());
    }
}
