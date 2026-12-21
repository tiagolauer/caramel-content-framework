using System;

namespace CaramelContentFramework.Api;

public static class CaramelContent
{
    public const string Guid = PluginInfo.Guid;

    private static ICaramelContentApi? api;

    public static bool IsReady => api is not null;

    public static ICaramelContentApi Api =>
        api ?? throw new InvalidOperationException(
            $"Caramel Content Framework is not ready. Add [BepInDependency(CaramelContent.Guid)] to your plugin so it loads after {PluginInfo.Name}.");

    internal static void Publish(ICaramelContentApi value) => api = value;
}
