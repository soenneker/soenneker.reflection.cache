using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Soenneker.Reflection.Cache.Attributes.Abstract;
using Soenneker.Reflection.Cache.Constructors;
using Soenneker.Reflection.Cache.Members;
using Soenneker.Reflection.Cache.Methods;
using Soenneker.Reflection.Cache.Types;
using Soenneker.Reflection.Cache.Utils;

namespace Soenneker.Reflection.Cache.Attributes;

/// <inheritdoc cref="ICachedCustomAttributes"/>
public sealed class CachedCustomAttributes : ICachedCustomAttributes
{
    private readonly MemberInfo? _member;

    private ValueLazy<CachedAttribute[]> _cachedCustomAttributes;
    private ValueLazy<object[]> _cachedObjects;
    private ValueAtomicLock _sync;
    private readonly CachedTypes _cachedTypes;
    private readonly bool _threadSafe;

    public CachedCustomAttributes(CachedType cachedType, CachedTypes cachedTypes, bool threadSafe = true)
    {
        _cachedTypes = cachedTypes;
        _member = cachedType?.Type;
        _threadSafe = threadSafe;
    }

    public CachedCustomAttributes(CachedMethod cachedMethod, CachedTypes cachedTypes, bool threadSafe = true)
    {
        _cachedTypes = cachedTypes;
        _member = cachedMethod?.MethodInfo;
        _threadSafe = threadSafe;
    }

    public CachedCustomAttributes(CachedConstructor cachedConstructor, CachedTypes cachedTypes, bool threadSafe = true)
    {
        _cachedTypes = cachedTypes;
        _member = cachedConstructor?.ConstructorInfo;
        _threadSafe = threadSafe;
    }

    public CachedCustomAttributes(CachedMember cachedMember, CachedTypes cachedTypes, bool threadSafe = true)
    {
        _cachedTypes = cachedTypes;
        _member = cachedMember?.MemberInfo;
        _threadSafe = threadSafe;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private object[] GetObjectsCache() =>
        _cachedObjects.TryGetValue(out object[]? cached) ? cached : InitializeObjects();

    private object[] InitializeObjects() =>
        _cachedObjects.GetOrCreate(_threadSafe, ref _sync, this, static self => self.LoadObjects());

    private object[] LoadObjects() => _member?.GetCustomAttributes(inherit: true) ?? [];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private CachedAttribute[] GetCachedAttributesCache() =>
        _cachedCustomAttributes.TryGetValue(out CachedAttribute[]? cached) ? cached : InitializeCachedAttributes();

    private CachedAttribute[] InitializeCachedAttributes()
    {
        object[] attributes = GetObjectsCache();
        return _cachedCustomAttributes.GetOrCreate(_threadSafe, ref _sync, (Self: this, Attributes: attributes),
            static state => state.Self.BuildCachedAttributes(state.Attributes));
    }

    private CachedAttribute[] BuildCachedAttributes(object[] attributes)
    {
        if (attributes.Length == 0)
            return [];

        var result = new CachedAttribute[attributes.Length];

        for (var i = 0; i < attributes.Length; i++)
            result[i] = new CachedAttribute(attributes[i], _cachedTypes, _threadSafe);

        return result;
    }

    public T? GetCachedCustomAttribute<T>(bool inherit = true) where T : Attribute
    {
        if (inherit)
        {
            object[] attrs = GetObjectsCache();

            for (var i = 0; i < attrs.Length; i++)
            {
                if (attrs[i] is T match)
                    return match;
            }

            return null;
        }

        return _member?.GetCustomAttribute<T>(inherit: false);
    }

    public CachedAttribute[] GetCachedCustomAttributes()
    {
        return GetCachedAttributesCache();
    }

    public object[] GetCustomAttributes()
    {
        return GetObjectsCache();
    }
}
