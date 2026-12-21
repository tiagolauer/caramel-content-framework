using System;
using System.Collections.Generic;
using System.Reflection;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Infrastructure;
using CaramelContentFramework.SaveGuard;
using HarmonyLib;

namespace CaramelContentFramework.Adapters;

public sealed class StorageGuardAdapter : IGameAdapter
{
    private const string WriteMethod = "Write";
    private const string CachedRawField = "cachedRaw";

    private static readonly Dictionary<Type, Binding> bindings = new();
    private static StorageGuard? guard;

    private readonly IStorageFormat format;

    public StorageGuardAdapter(IStorageFormat format, StorageGuard storageGuard)
    {
        this.format = format;
        guard = storageGuard;
    }

    public string Name => $"Save guard: {format.Name}";

    public Result Install(HarmonyPatcher patcher)
    {
        var cache = AccessTools.Field(format.StorageType, CachedRawField);
        if (cache is null || !cache.IsStatic || cache.FieldType != typeof(string))
        {
            return Result.Fail($"{format.StorageType.Name}.{CachedRawField} was not found; the game may have been updated");
        }

        bindings[format.StorageType] = new Binding(format, cache);
        var prefix = patcher.Prefix(format.StorageType, WriteMethod, Type.EmptyTypes, typeof(StorageGuardAdapter), nameof(WritePrefix));
        var installed = prefix.IsFailure
            ? prefix
            : patcher.Postfix(format.StorageType, WriteMethod, Type.EmptyTypes, typeof(StorageGuardAdapter), nameof(WritePostfix));
        if (installed.IsFailure)
        {
            bindings.Remove(format.StorageType);
        }

        return installed;
    }

    private static void WritePrefix(MethodBase __originalMethod, out string? __state)
    {
        __state = guard is not null && TryBinding(__originalMethod, out var binding)
            ? GamePrefs.GetString(binding.Format.SaveKey)
            : null;
    }

    private static void WritePostfix(MethodBase __originalMethod, string? __state)
    {
        if (guard is null || __state is null || !TryBinding(__originalMethod, out var binding))
        {
            return;
        }

        guard.AfterWrite(binding.Format, __state, raw => binding.Cache.SetValue(null, raw));
    }

    private static bool TryBinding(MethodBase method, out Binding binding)
    {
        binding = null!;
        return method.DeclaringType is not null && bindings.TryGetValue(method.DeclaringType, out binding!);
    }

    private sealed class Binding
    {
        public Binding(IStorageFormat format, FieldInfo cache)
        {
            Format = format;
            Cache = cache;
        }

        public IStorageFormat Format { get; }

        public FieldInfo Cache { get; }
    }
}
