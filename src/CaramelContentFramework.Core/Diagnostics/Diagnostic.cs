namespace CaramelContentFramework.Core.Diagnostics;

public enum DiagnosticSeverity
{
    Info,
    Warning,
    Error
}

public sealed record SourceLocation(string File, string? JsonPath = null, int Line = 0, int Column = 0)
{
    public override string ToString()
    {
        var position = Line > 0 ? $"{File}:{Line}:{Column}" : File;
        return JsonPath is null ? position : $"{position} at {JsonPath}";
    }
}

public sealed record Diagnostic(DiagnosticSeverity Severity, string Code, string Message, SourceLocation? Location = null)
{
    public override string ToString() =>
        Location is null
            ? $"[{Severity}] {Code} {Message}"
            : $"[{Severity}] {Code} {Message} ({Location})";
}
