using BepInEx.Logging;

namespace CaramelContentFramework.Infrastructure;

public interface IFrameworkLog
{
    void Info(string message);

    void Warning(string message);

    void Error(string message);

    void Debug(string message);
}

public sealed class BepInExLog : IFrameworkLog
{
    private readonly ManualLogSource source;

    public BepInExLog(ManualLogSource source)
    {
        this.source = source;
    }

    public void Info(string message) => source.LogInfo(message);

    public void Warning(string message) => source.LogWarning(message);

    public void Error(string message) => source.LogError(message);

    public void Debug(string message) => source.LogDebug(message);
}
