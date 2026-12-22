using System.Reflection;
using CaramelContentFramework.Core.Loading;
using CaramelContentFramework.Core.Versioning;

namespace CaramelContentFramework.Cli;

public static class FrameworkBuild
{
    private const string UnknownVersion = "0.0.0";
    private const char BuildMetadataSeparator = '+';

    public static SemanticVersion Version { get; } = Read();

    private static SemanticVersion Read()
    {
        var informational = typeof(PackLoader).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? UnknownVersion;
        var parsed = SemanticVersion.Parse(informational.Split(BuildMetadataSeparator)[0]);
        return parsed.IsSuccess ? parsed.Value : SemanticVersion.Parse(UnknownVersion).Value;
    }
}
