using System;
using System.Collections.Generic;

namespace CaramelContentFramework.Infrastructure;

public sealed class AdapterHost
{
    private const string ActiveDetail = "patched";

    private readonly Func<string, HarmonyPatcher> createPatcher;
    private readonly IFrameworkLog log;
    private readonly List<AdapterStatus> statuses = new();

    public AdapterHost(Func<string, HarmonyPatcher> createPatcher, IFrameworkLog log)
    {
        this.createPatcher = createPatcher;
        this.log = log;
    }

    public IReadOnlyList<AdapterStatus> Statuses => statuses;

    public void InstallAll(IEnumerable<IGameAdapter> adapters)
    {
        foreach (var adapter in adapters)
        {
            statuses.Add(Install(adapter));
        }
    }

    private AdapterStatus Install(IGameAdapter adapter)
    {
        var patcher = createPatcher(adapter.Name);
        var result = adapter.Install(patcher);
        if (result.IsFailure)
        {
            patcher.UnpatchAll();
            log.Error($"Adapter {adapter.Name} is disabled: {result.Error}");
            return new AdapterStatus(adapter.Name, AdapterState.Failed, result.Error!);
        }

        log.Info($"Adapter {adapter.Name}: {ActiveDetail}");
        return new AdapterStatus(adapter.Name, AdapterState.Active, ActiveDetail);
    }
}
