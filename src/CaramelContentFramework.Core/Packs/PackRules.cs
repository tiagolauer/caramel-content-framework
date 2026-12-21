using System.Text.RegularExpressions;

namespace CaramelContentFramework.Core.Packs;

public static class PackRules
{
    public const string ManifestFileName = "ccf-pack.json";
    public const string ContentDirectory = "content";
    public const string TranslationsDirectory = "i18n";
    public const string ContentFilePattern = "*.json";
    public const int CurrentFormat = 1;
    public const int MaxDiscoveryDepth = 5;
    public const int MaxPackIdLength = 64;
    public const int MaxLocalIdLength = 48;

    public const string PackIdHint = "lowercase 'author.mod', letters, digits, '_' or '-', separated by dots";
    public const string LocalIdHint = "lowercase letters, digits and '_'";
    public const string LanguageCodeHint = "a lowercase code such as 'pt', 'pl' or 'zh-hans'";

    public static readonly Regex PackIdPattern = new(
        "^(?=.{3,64}$)[a-z0-9][a-z0-9_-]*(\\.[a-z0-9][a-z0-9_-]*)+$",
        RegexOptions.CultureInvariant);

    public static readonly Regex LocalIdPattern = new(
        "^(?=.{1,48}$)[a-z0-9][a-z0-9_]*$",
        RegexOptions.CultureInvariant);

    public static readonly Regex LanguageCodePattern = new(
        "^[a-z]{2,3}(-[a-z0-9]{2,8})?$",
        RegexOptions.CultureInvariant);
}
