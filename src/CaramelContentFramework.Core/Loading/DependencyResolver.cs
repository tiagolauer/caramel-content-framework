using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Packs;

namespace CaramelContentFramework.Core.Loading;

public static class DependencyResolver
{
    public static ResolutionResult Resolve(IReadOnlyList<PackCandidate> candidates, DiagnosticBag diagnostics)
    {
        var active = new SortedDictionary<string, PackCandidate>(StringComparer.Ordinal);
        foreach (var candidate in candidates)
        {
            active[candidate.Manifest.Id] = candidate;
        }

        var rejected = new List<RejectedPack>();
        while (true)
        {
            if (RejectUnsatisfied(active, rejected, diagnostics))
            {
                continue;
            }

            var (ordered, cyclic) = Order(active);
            if (cyclic.Count == 0)
            {
                WarnIgnoredOptionals(ordered, active, diagnostics);
                return new ResolutionResult(ordered, rejected);
            }

            var members = string.Join(", ", cyclic);
            foreach (var id in cyclic)
            {
                var candidate = active[id];
                var reason = $"its dependencies form a cycle ({members})";
                diagnostics.Error(DiagnosticCodes.DependencyCycle, $"{id} is not loaded: {reason}", new SourceLocation(candidate.ManifestFile));
                rejected.Add(new RejectedPack(id, candidate.ManifestFile, reason));
                active.Remove(id);
            }
        }
    }

    private static bool RejectUnsatisfied(
        SortedDictionary<string, PackCandidate> active,
        List<RejectedPack> rejected,
        DiagnosticBag diagnostics)
    {
        var removals = new List<(PackCandidate Candidate, string Code, string Reason)>();
        foreach (var candidate in active.Values)
        {
            foreach (var dependency in candidate.Manifest.Dependencies.Where(dependency => !dependency.Optional))
            {
                var problem = Check(dependency, active, rejected);
                if (problem is not null)
                {
                    removals.Add((candidate, problem.Value.Code, problem.Value.Reason));
                    break;
                }
            }
        }

        foreach (var (candidate, code, reason) in removals)
        {
            var id = candidate.Manifest.Id;
            diagnostics.Error(code, $"{id} is not loaded: {reason}", new SourceLocation(candidate.ManifestFile));
            rejected.Add(new RejectedPack(id, candidate.ManifestFile, reason));
            active.Remove(id);
        }

        return removals.Count > 0;
    }

    private static (string Code, string Reason)? Check(
        PackDependency dependency,
        SortedDictionary<string, PackCandidate> active,
        IReadOnlyList<RejectedPack> rejected)
    {
        if (active.TryGetValue(dependency.Id, out var found))
        {
            return dependency.Version.IsSatisfiedBy(found.Manifest.Version)
                ? null
                : (DiagnosticCodes.DependencyVersionMismatch, $"it needs {dependency.Id} {dependency.Version}, but {found.Manifest.Version} is installed");
        }

        return rejected.Any(pack => pack.Id == dependency.Id)
            ? (DiagnosticCodes.DependencyRejected, $"it needs {dependency.Id}, which failed to load")
            : (DiagnosticCodes.MissingDependency, $"it needs {dependency.Id} {dependency.Version}, which is not installed");
    }

    private static (IReadOnlyList<PackCandidate> Ordered, IReadOnlyList<string> Cyclic) Order(
        SortedDictionary<string, PackCandidate> active)
    {
        var dependents = active.Keys.ToDictionary(id => id, _ => new List<string>(), StringComparer.Ordinal);
        var pending = active.Keys.ToDictionary(id => id, _ => 0, StringComparer.Ordinal);
        foreach (var candidate in active.Values)
        {
            foreach (var dependency in candidate.Manifest.Dependencies)
            {
                if (!active.TryGetValue(dependency.Id, out var found) || !dependency.Version.IsSatisfiedBy(found.Manifest.Version))
                {
                    continue;
                }

                dependents[dependency.Id].Add(candidate.Manifest.Id);
                pending[candidate.Manifest.Id]++;
            }
        }

        var ready = new SortedSet<string>(pending.Where(pair => pair.Value == 0).Select(pair => pair.Key), StringComparer.Ordinal);
        var ordered = new List<PackCandidate>();
        while (ready.Count > 0)
        {
            var next = ready.Min!;
            ready.Remove(next);
            ordered.Add(active[next]);
            foreach (var dependent in dependents[next])
            {
                if (--pending[dependent] == 0)
                {
                    ready.Add(dependent);
                }
            }
        }

        var cyclic = pending.Where(pair => pair.Value > 0).Select(pair => pair.Key).ToArray();
        return (ordered, cyclic);
    }

    private static void WarnIgnoredOptionals(
        IReadOnlyList<PackCandidate> ordered,
        SortedDictionary<string, PackCandidate> active,
        DiagnosticBag diagnostics)
    {
        foreach (var candidate in ordered)
        {
            foreach (var dependency in candidate.Manifest.Dependencies.Where(dependency => dependency.Optional))
            {
                if (active.TryGetValue(dependency.Id, out var found) && !dependency.Version.IsSatisfiedBy(found.Manifest.Version))
                {
                    diagnostics.Warning(
                        DiagnosticCodes.OptionalDependencyIgnored,
                        $"{candidate.Manifest.Id} works better with {dependency.Id} {dependency.Version}, but {found.Manifest.Version} is installed; loading without it",
                        new SourceLocation(candidate.ManifestFile));
                }
            }
        }
    }
}
