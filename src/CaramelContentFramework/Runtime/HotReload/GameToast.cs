using System;
using System.Linq;
using System.Reflection;
using CaramelContentFramework.Infrastructure;
using HarmonyLib;

namespace CaramelContentFramework.Runtime.HotReload;

public sealed class GameToast
{
    private const string NotificationType = "HUDNotification";
    private const string InstanceProperty = "Instance";
    private const string ShowMethod = "Show";
    private const string GoodKind = "Good";
    private const string BadKind = "Deny";
    private const int MessageIndex = 0;
    private const int KindIndex = 1;

    private readonly PropertyInfo? instance;
    private readonly MethodInfo? show;
    private readonly ParameterInfo[] parameters = Array.Empty<ParameterInfo>();

    public GameToast(IFrameworkLog log)
    {
        var type = AccessTools.TypeByName(NotificationType);
        var property = type is null ? null : AccessTools.Property(type, InstanceProperty);
        var method = type is null ? null : AccessTools.Method(type, ShowMethod);
        if (property is null || method is null || !Fits(method.GetParameters()))
        {
            log.Warning($"Notices inside the game are off: {NotificationType}.{ShowMethod} was not found as expected; the game may have been updated");
            return;
        }

        instance = property;
        show = method;
        parameters = method.GetParameters();
    }

    public void Good(string message) => Show(message, GoodKind);

    public void Bad(string message) => Show(message, BadKind);

    private static bool Fits(ParameterInfo[] found) =>
        found.Length > KindIndex &&
        found[MessageIndex].ParameterType == typeof(string) &&
        found[KindIndex].ParameterType.IsEnum &&
        Enum.IsDefined(found[KindIndex].ParameterType, GoodKind) &&
        Enum.IsDefined(found[KindIndex].ParameterType, BadKind) &&
        found.Skip(KindIndex + 1).All(parameter => parameter.HasDefaultValue);

    private void Show(string message, string kind)
    {
        if (instance is null || show is null)
        {
            return;
        }

        var target = instance.GetValue(null);
        if (target is null || (target is UnityEngine.Object unityObject && unityObject == null))
        {
            return;
        }

        var arguments = parameters.Select(parameter => parameter.HasDefaultValue ? parameter.DefaultValue : null).ToArray();
        arguments[MessageIndex] = message;
        arguments[KindIndex] = Enum.Parse(parameters[KindIndex].ParameterType, kind);
        show.Invoke(target, arguments);
    }
}
