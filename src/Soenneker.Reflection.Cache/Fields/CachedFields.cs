using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Soenneker.Reflection.Cache.Fields.Abstract;
using Soenneker.Reflection.Cache.Types;

namespace Soenneker.Reflection.Cache.Fields;

/// <inheritdoc cref="ICachedFields"/>
public sealed class CachedFields : ICachedFields
{
    private readonly CachedFieldsCache _built;

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public CachedFields(CachedType cachedType, CachedTypes cachedTypes, bool threadSafe = true)
    {
        ArgumentNullException.ThrowIfNull(cachedType);
        ArgumentNullException.ThrowIfNull(cachedTypes);

        _built = BuildAll(cachedType, cachedTypes, threadSafe);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static CachedFieldsCache BuildAll(CachedType cachedType, CachedTypes cachedTypes, bool threadSafe)
    {
        // One reflection hit + one allocation of FieldInfo[]
        FieldInfo[] fields = cachedType.Type!.GetFields(cachedTypes.Options.FieldFlags);
        int len = fields.Length;

        if (len == 0)
            return new CachedFieldsCache([], FrozenDictionary<string, CachedField>.Empty, fields);

        var cached = new CachedField[len];
        var dict = new Dictionary<string, CachedField>(len, StringComparer.Ordinal);

        for (var i = 0; i < len; i++)
        {
            FieldInfo fi = fields[i];
            var cf = new CachedField(fi, cachedTypes, threadSafe);
            cached[i] = cf;
            dict[fi.Name] = cf; // field names are unique per type for given BindingFlags
        }

        return new CachedFieldsCache(
            cached,
            dict.ToFrozenDictionary(StringComparer.Ordinal),
            fields // keep original FieldInfo[] so we don't re-convert later
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public FieldInfo? GetField(string name)
        => GetCachedField(name)?.FieldInfo;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedField? GetCachedField(string name)
    {
        // Fast, allocation-free lookup
        return _built.MapByName.GetValueOrDefault(name);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public FieldInfo[] GetFields()
        => _built.FieldInfos;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedField[] GetCachedFields()
        => _built.CachedArray;
}
