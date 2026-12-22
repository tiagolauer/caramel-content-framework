namespace CaramelContentFramework.Core.Diagnostics;

public static class DiagnosticCodes
{
    public const string JsonSyntax = "CCF001";
    public const string FileUnreadable = "CCF002";

    public const string UnsupportedFormat = "CCF011";
    public const string DuplicatePack = "CCF013";
    public const string FrameworkVersionMismatch = "CCF014";

    public const string MissingDependency = "CCF020";
    public const string DependencyVersionMismatch = "CCF021";
    public const string DependencyCycle = "CCF022";
    public const string DependencyRejected = "CCF023";
    public const string OptionalDependencyIgnored = "CCF024";

    public const string UnknownField = "CCF030";
    public const string InvalidValue = "CCF031";
    public const string MissingRequiredField = "CCF032";
    public const string WrongType = "CCF033";
    public const string UnknownSection = "CCF034";
    public const string DuplicateContentId = "CCF035";
    public const string AssetNotFound = "CCF036";
    public const string UnsafePath = "CCF037";
    public const string KindIdCollision = "CCF038";

    public const string InvalidLanguageCode = "CCF040";
    public const string TranslationConflict = "CCF042";
    public const string LanguageConflict = "CCF043";

    public const string PackLoaded = "CCF050";
    public const string NoPacksFound = "CCF051";
}
