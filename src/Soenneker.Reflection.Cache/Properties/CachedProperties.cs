using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Soenneker.Reflection.Cache.Properties.Abstract;
using Soenneker.Reflection.Cache.Types;

namespace Soenneker.Reflection.Cache.Properties;

/// <inheritdoc cref="ICachedProperties"/>
public sealed class CachedProperties : ICachedProperties
{
    private readonly CachedPropertiesCache _built;

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public CachedProperties(CachedType cachedType, CachedTypes cachedTypes, bool threadSafe = true)
    {
        ArgumentNullException.ThrowIfNull(cachedType);
        ArgumentNullException.ThrowIfNull(cachedTypes);

        _built = BuildAll(cachedType, cachedTypes, threadSafe);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static CachedPropertiesCache BuildAll(CachedType cachedType, CachedTypes cachedTypes, bool threadSafe)
    {
        // Single reflection hit; reuse array
        PropertyInfo[] props = cachedType.Type!.GetProperties(cachedTypes.Options.PropertyFlags);
        int len = props.Length;

        if (len == 0)
            return new CachedPropertiesCache([], FrozenDictionary<string, CachedProperty>.Empty, props);

        var cached = new CachedProperty[len];
        var dict = new Dictionary<string, CachedProperty>(len, StringComparer.Ordinal);

        for (var i = 0; i < len; i++)
        {
            PropertyInfo pi = props[i];
            var cp = new CachedProperty(pi, cachedTypes, threadSafe);
            cached[i] = cp;

            // Property names are unique per declaring type for given flags; using name matches original behavior.
            // If you want to guard against rare name collisions across hides/new, consider key $"{pi.DeclaringType!.FullName}|{pi.Name}".
            dict[pi.Name] = cp;
        }

        return new CachedPropertiesCache(cached, dict.ToFrozenDictionary(StringComparer.Ordinal), props);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PropertyInfo? GetProperty(string name) => GetCachedProperty(name)?.PropertyInfo;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedProperty? GetCachedProperty(string name) => _built.MapByName.GetValueOrDefault(name);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PropertyInfo[] GetProperties() => _built.PropertyInfos;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedProperty[] GetCachedProperties() => _built.CachedArray;
}
