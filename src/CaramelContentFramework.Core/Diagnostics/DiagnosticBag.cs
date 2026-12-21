using System.Collections.Generic;
using System.Linq;

namespace CaramelContentFramework.Core.Diagnostics;

public sealed class DiagnosticBag
{
    private readonly List<Diagnostic> items = new();

    public IReadOnlyList<Diagnostic> All => items;

    public int ErrorCount => items.Count(item => item.Severity == DiagnosticSeverity.Error);

    public int WarningCount => items.Count(item => item.Severity == DiagnosticSeverity.Warning);

    public bool HasErrors => items.Any(item => item.Severity == DiagnosticSeverity.Error);

    public void Error(string code, string message, SourceLocation? location = null) =>
        items.Add(new Diagnostic(DiagnosticSeverity.Error, code, message, location));

    public void Warning(string code, string message, SourceLocation? location = null) =>
        items.Add(new Diagnostic(DiagnosticSeverity.Warning, code, message, location));

    public void Info(string code, string message, SourceLocation? location = null) =>
        items.Add(new Diagnostic(DiagnosticSeverity.Info, code, message, location));

    public void Add(Diagnostic diagnostic) => items.Add(diagnostic);

    public void AddRange(IEnumerable<Diagnostic> diagnostics) => items.AddRange(diagnostics);
}
