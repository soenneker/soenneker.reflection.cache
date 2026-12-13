using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Soenneker.Reflection.Cache.Constructors;
using Soenneker.Reflection.Cache.Methods;
using Soenneker.Reflection.Cache.Parameters.Abstract;
using Soenneker.Reflection.Cache.Types;

namespace Soenneker.Reflection.Cache.Parameters;

/// <inheritdoc cref="ICachedParameters"/>
public sealed class CachedParameters : ICachedParameters
{
    private readonly CachedParametersCache _built;

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public CachedParameters(CachedMethod cachedMethod, CachedTypes cachedTypes, bool threadSafe = true)
    {
        if (cachedMethod is null) throw new ArgumentNullException(nameof(cachedMethod));
        ArgumentNullException.ThrowIfNull(cachedTypes);
        _built = BuildAll(cachedMethod.MethodInfo?.GetParameters() ?? [], cachedTypes);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public CachedParameters(CachedConstructor cachedConstructor, CachedTypes cachedTypes, bool threadSafe = true)
    {
        if (cachedConstructor is null) throw new ArgumentNullException(nameof(cachedConstructor));
        ArgumentNullException.ThrowIfNull(cachedTypes);
        _built = BuildAll(cachedConstructor.ConstructorInfo?.GetParameters() ?? [], cachedTypes);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal CachedParameters(ParameterInfo[] parameterInfos, CachedTypes cachedTypes)
    {
        _built = BuildAll(parameterInfos, cachedTypes);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    private static CachedParametersCache BuildAll(ParameterInfo[] paramInfos, CachedTypes typesCache)
    {
        int len = paramInfos.Length;

        if (len == 0)
        {
            return new CachedParametersCache(
                [],
                [],
                [],
                []
            );
        }

        var cachedParams = new CachedParameter[len];
        var cachedTypes = new CachedType[len];
        var types = new Type[len];

        for (var i = 0; i < len; i++)
        {
            ParameterInfo pi = paramInfos[i];
            CachedType ct = typesCache.GetCachedType(pi.ParameterType);
            cachedParams[i] = new CachedParameter(pi, ct);
            cachedTypes[i] = ct;
            types[i] = ct.Type!; // cachedTypes guarantees non-null Type
        }

        return new CachedParametersCache(cachedParams, paramInfos, cachedTypes, types);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedParameter[] GetCachedParameters() => _built.CachedParams;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ParameterInfo[] GetParameters() => _built.ParamInfos;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Type[] GetParameterTypes() => _built.Types;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CachedType[] GetCachedParameterTypes() => _built.CachedTypes;
}
