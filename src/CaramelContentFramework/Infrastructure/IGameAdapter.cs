using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Infrastructure;

public interface IGameAdapter
{
    string Name { get; }

    Result Install(HarmonyPatcher patcher);
}

public enum AdapterState
{
    Active,
    Failed
}

public sealed record AdapterStatus(string Name, AdapterState State, string Detail);
