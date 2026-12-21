using System;
using System.Reflection;
using CaramelContentFramework.Core.Results;
using HarmonyLib;

namespace CaramelContentFramework.Infrastructure;

public sealed class HarmonyPatcher
{
    private readonly Harmony harmony;

    public HarmonyPatcher(Harmony harmony)
    {
        this.harmony = harmony;
    }

    public Result Prefix(Type target, string method, Type[]? parameters, Type patchClass, string patchMethod) =>
        Apply(target, method, parameters, patchClass, patchMethod, isPrefix: true);

    public Result Postfix(Type target, string method, Type[]? parameters, Type patchClass, string patchMethod) =>
        Apply(target, method, parameters, patchClass, patchMethod, isPrefix: false);

    public Result Transpiler(MethodBase original, Type patchClass, string patchMethod)
    {
        var patch = AccessTools.Method(patchClass, patchMethod);
        if (patch is null)
        {
            return Result.Fail($"{patchClass.Name}.{patchMethod} was not found in the framework");
        }

        try
        {
            harmony.Patch(original, transpiler: new HarmonyMethod(patch));
            return Result.Ok();
        }
        catch (Exception exception) when (exception is HarmonyException or ArgumentException or InvalidOperationException or TargetInvocationException)
        {
            return Result.Fail($"rewriting {original.DeclaringType?.Name}.{original.Name} failed: {exception.Message}");
        }
    }

    public void RemoveTranspilers(MethodBase original) =>
        harmony.Unpatch(original, HarmonyPatchType.Transpiler, harmony.Id);

    private Result Apply(Type target, string method, Type[]? parameters, Type patchClass, string patchMethod, bool isPrefix)
    {
        var original = AccessTools.Method(target, method, parameters);
        if (original is null)
        {
            return Result.Fail($"{target.Name}.{method} was not found; the game may have been updated");
        }

        var patch = AccessTools.Method(patchClass, patchMethod);
        if (patch is null)
        {
            return Result.Fail($"{patchClass.Name}.{patchMethod} was not found in the framework");
        }

        try
        {
            var harmonyMethod = new HarmonyMethod(patch);
            harmony.Patch(original, prefix: isPrefix ? harmonyMethod : null, postfix: isPrefix ? null : harmonyMethod);
            return Result.Ok();
        }
        catch (Exception exception) when (exception is HarmonyException or ArgumentException or InvalidOperationException or TargetInvocationException)
        {
            return Result.Fail($"patching {target.Name}.{method} failed: {exception.Message}");
        }
    }

    public void UnpatchAll() => harmony.UnpatchSelf();
}
