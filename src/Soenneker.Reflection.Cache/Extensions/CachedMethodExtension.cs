using System;
using Soenneker.Reflection.Cache.Methods;
using Soenneker.Reflection.Cache.Utils;

namespace Soenneker.Reflection.Cache.Extensions;

/// <summary>
/// Provides signature helpers for cached methods.
/// </summary>
public static class CachedMethodExtension
{
    /// <summary>
    /// Computes a hash key from the method name and parameter types.
    /// </summary>
    /// <param name="cachedMethod">The cached method.</param>
    /// <returns>A hash representing the method signature.</returns>
    /// <exception cref="InvalidOperationException">The cached method has no method metadata.</exception>
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public static int ToHashKey(this CachedMethod cachedMethod)
    {
        ArgumentNullException.ThrowIfNull(cachedMethod);
        if (cachedMethod.MethodInfo is null)
            throw new InvalidOperationException("Cannot hash a cached method without method metadata.");

        Type[] parameterTypes = cachedMethod.GetCachedParameters()!.GetParameterTypes();

        return ReflectionCacheUtil.GetCacheKeyForMethod(cachedMethod.MethodInfo.Name, parameterTypes);
    }
}
