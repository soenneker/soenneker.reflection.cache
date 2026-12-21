using Soenneker.Reflection.Cache.Methods.Abstract;
using Soenneker.Reflection.Cache.Types;
using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;

namespace Soenneker.Reflection.Cache.Methods;

/// <inheritdoc cref="ICachedMethods"/>
public sealed class CachedMethods : ICachedMethods
{
    private readonly CachedMethodsCache _built;

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public CachedMethods(CachedType cachedType, CachedTypes cachedTypes, bool threadSafe = true)
    {
        ArgumentNullException.ThrowIfNull(cachedType);
        ArgumentNullException.ThrowIfNull(cachedTypes);

        _built = BuildAll(cachedType, cachedTypes, threadSafe);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static CachedMethodsCache BuildAll(CachedType cachedType, CachedTypes cachedTypes, bool threadSafe)
    {
        // Single reflection hit
        MethodInfo[] methodInfos = cachedType.Type!.GetMethods(cachedTypes.Options.MethodFlags);
        int count = methodInfos.Length;

        if (count == 0)
            return new CachedMethodsCache([], FrozenDictionary<string, CachedMethod[]>.Empty, methodInfos);

        var methods = new CachedMethod[count];
        // Link each overload to the preceding method with the same name.
        Span<int> previous = count <= 512 ? stackalloc int[count] : new int[count];
        var groups = new Dictionary<string, (int Last, int Size)>(Math.Min(count, 128), StringComparer.Ordinal);
        for (int i = 0; i < count; i++)
        {
            var method = new CachedMethod(methodInfos[i], cachedTypes, threadSafe);
            methods[i] = method;
            ref (int Last, int Size) group = ref CollectionsMarshal.GetValueRefOrAddDefault(groups, method.Name!, out _);
            previous[i] = group.Last;
            group.Last = i;
            group.Size++;
        }

        var byName = new Dictionary<string, CachedMethod[]>(groups.Count, StringComparer.Ordinal);
        foreach (var pair in groups)
        {
            (int index, int size) = pair.Value;
            var overloads = new CachedMethod[size];
            for (int i = size - 1; i >= 0; i--)
            {
                overloads[i] = methods[index];
                index = previous[index];
            }
            byName.Add(pair.Key, overloads);
        }

        FrozenDictionary<string, CachedMethod[]> methodsByName = byName.ToFrozenDictionary(StringComparer.Ordinal);

        return new CachedMethodsCache(methods, methodsByName, methodInfos);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedMethod[] GetCachedMethods() => _built.Methods;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MethodInfo?[] GetMethods() => _built.MethodInfos;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MethodInfo? GetMethod(string name) => GetCachedMethod(name)?.MethodInfo;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MethodInfo? GetMethod(string name, Type[] types) => GetCachedMethod(name, types)?.MethodInfo;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MethodInfo? GetMethod(string name, Type t0) => GetCachedMethod(name, t0)?.MethodInfo;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MethodInfo? GetMethod(string name, Type t0, Type t1) => GetCachedMethod(name, t0, t1)?.MethodInfo;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MethodInfo? GetMethod(string name, Type t0, Type t1, Type t2) => GetCachedMethod(name, t0, t1, t2)?.MethodInfo;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MethodInfo? GetMethod(string name, Type t0, Type t1, Type t2, Type t3) => GetCachedMethod(name, t0, t1, t2, t3)?.MethodInfo;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedMethod? GetCachedMethod(string name)
    {
        if (!_built.MethodsByName.TryGetValue(name, out CachedMethod[]? candidates) || candidates.Length == 0)
            return null;

        // If there is a single candidate, return it; otherwise prefer parameterless
        if (candidates.Length == 1)
            return candidates[0];

        for (var i = 0; i < candidates.Length; i++)
        {
            ParameterInfo[]? ps = candidates[i].GetParameters();
            if (ps.Length == 0)
                return candidates[i];
        }

        // Fallback: first candidate
        return candidates[0];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedMethod? GetCachedMethod(string name, Type[] parameterTypes)
    {
        if (!_built.MethodsByName.TryGetValue(name, out CachedMethod[]? candidates) || candidates.Length == 0)
            return null;

        for (var i = 0; i < candidates.Length; i++)
        {
            ParameterInfo[] ps = candidates[i].GetParameters();
            if (ps.Length != parameterTypes.Length)
                continue;

            var match = true;
            for (var j = 0; j < ps.Length; j++)
            {
                if (!ReferenceEquals(ps[j].ParameterType, parameterTypes[j]))
                {
                    match = false;
                    break;
                }
            }

            if (match)
                return candidates[i];
        }

        return null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedMethod? GetCachedMethod(string name, Type t0)
    {
        if (!_built.MethodsByName.TryGetValue(name, out CachedMethod[]? candidates) || candidates.Length == 0)
            return null;

        for (var i = 0; i < candidates.Length; i++)
        {
            ParameterInfo[] ps = candidates[i].GetParameters();
            if (ps.Length != 1)
                continue;

            if (ReferenceEquals(ps[0].ParameterType, t0))
                return candidates[i];
        }

        return null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedMethod? GetCachedMethod(string name, Type t0, Type t1)
    {
        if (!_built.MethodsByName.TryGetValue(name, out CachedMethod[]? candidates) || candidates.Length == 0)
            return null;

        for (var i = 0; i < candidates.Length; i++)
        {
            ParameterInfo[] ps = candidates[i].GetParameters();
            if (ps.Length != 2)
                continue;

            if (ReferenceEquals(ps[0].ParameterType, t0) && ReferenceEquals(ps[1].ParameterType, t1))
                return candidates[i];
        }

        return null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedMethod? GetCachedMethod(string name, Type t0, Type t1, Type t2)
    {
        if (!_built.MethodsByName.TryGetValue(name, out CachedMethod[]? candidates) || candidates.Length == 0)
            return null;

        for (var i = 0; i < candidates.Length; i++)
        {
            ParameterInfo[] ps = candidates[i].GetParameters();
            if (ps.Length != 3)
                continue;

            if (ReferenceEquals(ps[0].ParameterType, t0) && ReferenceEquals(ps[1].ParameterType, t1) && ReferenceEquals(ps[2].ParameterType, t2))
                return candidates[i];
        }

        return null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedMethod? GetCachedMethod(string name, Type t0, Type t1, Type t2, Type t3)
    {
        if (!_built.MethodsByName.TryGetValue(name, out CachedMethod[]? candidates) || candidates.Length == 0)
            return null;

        for (var i = 0; i < candidates.Length; i++)
        {
            ParameterInfo[] ps = candidates[i].GetParameters();
            if (ps.Length != 4)
                continue;

            if (ReferenceEquals(ps[0].ParameterType, t0) && ReferenceEquals(ps[1].ParameterType, t1) && ReferenceEquals(ps[2].ParameterType, t2) &&
                ReferenceEquals(ps[3].ParameterType, t3))
                return candidates[i];
        }

        return null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedMethod? GetCachedMethod(string name, CachedType[] cachedParameterTypes)
    {
        if (!_built.MethodsByName.TryGetValue(name, out CachedMethod[]? candidates) || candidates.Length == 0)
            return null;

        int len = cachedParameterTypes?.Length ?? 0;

        for (var i = 0; i < candidates.Length; i++)
        {
            ParameterInfo[] ps = candidates[i].GetParameters();
            if (ps.Length != len)
                continue;

            var match = true;
            for (var j = 0; j < len; j++)
            {
                Type? t = cachedParameterTypes![j].Type;
                if (!ReferenceEquals(ps[j].ParameterType, t))
                {
                    match = false;
                    break;
                }
            }

            if (match)
                return candidates[i];
        }

        return null;
    }
}
