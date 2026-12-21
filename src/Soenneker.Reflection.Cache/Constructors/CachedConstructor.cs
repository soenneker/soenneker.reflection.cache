using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Soenneker.Reflection.Cache.Attributes;
using Soenneker.Reflection.Cache.Constructors.Abstract;
using Soenneker.Reflection.Cache.Parameters;
using Soenneker.Reflection.Cache.Types;
using Soenneker.Reflection.Cache.Utils;

namespace Soenneker.Reflection.Cache.Constructors;

/// <inheritdoc cref="ICachedConstructor"/>
public sealed partial class CachedConstructor : ICachedConstructor
{
    public ConstructorInfo? ConstructorInfo { get; }

    private ValueLazy<CachedCustomAttributes> _attributes;
    private ValueLazy<CachedParameters> _parameters;
    private ValueLazy<ParameterInfo[]> _parameterInfos;

    private readonly CachedTypes _cachedTypes;
    private readonly bool _threadSafe;

    // Arity-specialized invokers avoid params object[] allocations for common cases (1..4 args).
    private static readonly object _unsupportedInvoker = new();
    private ValueLazy<object> _specializedInvoker;
    private ValueAtomicLock _initializationLock;

    // Thread-static exact-length arrays for fallback Invoke paths (reflection requires exact parameter count).
    [ThreadStatic] private static object?[]? _tsArgs1;
    [ThreadStatic] private static object?[]? _tsArgs2;
    [ThreadStatic] private static object?[]? _tsArgs3;
    [ThreadStatic] private static object?[]? _tsArgs4;

    public CachedConstructor(ConstructorInfo? constructorInfo, CachedTypes cachedTypes, bool threadSafe = true)
    {
        ConstructorInfo = constructorInfo;
        _cachedTypes = cachedTypes;
        _threadSafe = threadSafe;
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private CachedParameters GetParametersCache() =>
        _parameters.GetOrCreate(_threadSafe, ref _initializationLock, this,
            static self => new CachedParameters(self.GetParameterInfos(), self._cachedTypes));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ParameterInfo[] GetParameterInfos() =>
        _parameterInfos.GetOrCreate(_threadSafe, ref _initializationLock, ConstructorInfo,
            static constructorInfo => constructorInfo?.GetParameters() ?? []);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private CachedCustomAttributes GetAttributesCache() =>
        _attributes.GetOrCreate(_threadSafe, ref _initializationLock, this,
            static self => new CachedCustomAttributes(self, self._cachedTypes, self._threadSafe));

    // A member has one fixed parameter count. Other arities still use the general fallback.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private object GetSpecializedInvoker() =>
        _specializedInvoker.TryGetValue(out object? invoker) ? invoker : InitializeSpecializedInvoker();

    private object InitializeSpecializedInvoker() =>
        _specializedInvoker.GetOrCreate(_threadSafe, ref _initializationLock, ConstructorInfo!, static member => BuildSpecializedInvoker(member));

    private static object BuildSpecializedInvoker(ConstructorInfo member)
    {
        try
        {
            ParameterInfo[] parameters = member.GetParameters();
            if (parameters.Length is < 1 or > 4)
                return _unsupportedInvoker;
            foreach (ParameterInfo parameter in parameters)
                if (IsByRefLikeOrByRef(parameter.ParameterType))
                    return _unsupportedInvoker;

            return parameters.Length switch
            {
                1 => BuildCtorInvoker1(member, parameters),
                2 => BuildCtorInvoker2(member, parameters),
                3 => BuildCtorInvoker3(member, parameters),
                4 => BuildCtorInvoker4(member, parameters),
                _ => _unsupportedInvoker
            };
        }
        catch
        {
            return _unsupportedInvoker;
        }
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public CachedParameter[] GetCachedParameters()
    {
        if (ConstructorInfo == null)
            return [];

        return GetParametersCache().GetCachedParameters();
    }

    public ParameterInfo[] GetParameters()
    {
        if (ConstructorInfo == null)
            return [];

        return GetParameterInfos();
    }

    public CachedAttribute[] GetCachedCustomAttributes()
    {
        if (ConstructorInfo == null)
            return [];

        return GetAttributesCache().GetCachedCustomAttributes();
    }

    public object[] GetCustomAttributes()
    {
        if (ConstructorInfo == null)
            return [];

        return GetAttributesCache().GetCustomAttributes();
    }

    public T? GetCachedCustomAttribute<T>(bool inherit = true) where T : Attribute
    {
        if (ConstructorInfo == null)
            return null;

        return GetAttributesCache().GetCachedCustomAttribute<T>(inherit);
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public Type[] GetParametersTypes()
    {
        if (ConstructorInfo == null)
            return [];

        return GetParametersCache().GetParameterTypes();
    }

    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    public CachedType[] GetCachedParameterTypes()
    {
        if (ConstructorInfo == null)
            return [];

        return GetParametersCache().GetCachedParameterTypes();
    }

    public object? Invoke()
    {
        if (ConstructorInfo == null)
            return null;

        return ConstructorInfo.Invoke(null);
    }

    public object? Invoke(params object[] param)
    {
        if (ConstructorInfo == null)
            return null;
        if (param.Length == 0)
            return Invoke();

        return ConstructorInfo.Invoke(param);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object? InvokeThreadStatic(ConstructorInfo ctor, object? arg0)
    {
        object?[] arr = _tsArgs1 ??= new object?[1];
        _tsArgs1 = null;
        try
        {
            arr[0] = arg0;
            return ctor.Invoke(arr);
        }
        finally
        {
            arr[0] = null;
            _tsArgs1 ??= arr;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object? InvokeThreadStatic(ConstructorInfo ctor, object? arg0, object? arg1)
    {
        object?[] arr = _tsArgs2 ??= new object?[2];
        _tsArgs2 = null;
        try
        {
            arr[0] = arg0;
            arr[1] = arg1;
            return ctor.Invoke(arr);
        }
        finally
        {
            arr[0] = null;
            arr[1] = null;
            _tsArgs2 ??= arr;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object? InvokeThreadStatic(ConstructorInfo ctor, object? arg0, object? arg1, object? arg2)
    {
        object?[] arr = _tsArgs3 ??= new object?[3];
        _tsArgs3 = null;
        try
        {
            arr[0] = arg0;
            arr[1] = arg1;
            arr[2] = arg2;
            return ctor.Invoke(arr);
        }
        finally
        {
            arr[0] = null;
            arr[1] = null;
            arr[2] = null;
            _tsArgs3 ??= arr;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object? InvokeThreadStatic(ConstructorInfo ctor, object? arg0, object? arg1, object? arg2, object? arg3)
    {
        object?[] arr = _tsArgs4 ??= new object?[4];
        _tsArgs4 = null;
        try
        {
            arr[0] = arg0;
            arr[1] = arg1;
            arr[2] = arg2;
            arr[3] = arg3;
            return ctor.Invoke(arr);
        }
        finally
        {
            arr[0] = null;
            arr[1] = null;
            arr[2] = null;
            arr[3] = null;
            _tsArgs4 ??= arr;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public object? Invoke(object? arg0)
    {
        if (ConstructorInfo is null)
            return null;

        object invoker = GetSpecializedInvoker();
        if (invoker.GetType() == typeof(Func<object?, object?>))
            return ((Func<object?, object?>)invoker)(arg0);

        return InvokeThreadStatic(ConstructorInfo, arg0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public object? Invoke(object? arg0, object? arg1)
    {
        if (ConstructorInfo is null)
            return null;

        object invoker = GetSpecializedInvoker();
        if (invoker.GetType() == typeof(Func<object?, object?, object?>))
            return ((Func<object?, object?, object?>)invoker)(arg0, arg1);

        return InvokeThreadStatic(ConstructorInfo, arg0, arg1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public object? Invoke(object? arg0, object? arg1, object? arg2)
    {
        if (ConstructorInfo is null)
            return null;

        object invoker = GetSpecializedInvoker();
        if (invoker.GetType() == typeof(Func<object?, object?, object?, object?>))
            return ((Func<object?, object?, object?, object?>)invoker)(arg0, arg1, arg2);

        return InvokeThreadStatic(ConstructorInfo, arg0, arg1, arg2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public object? Invoke(object? arg0, object? arg1, object? arg2, object? arg3)
    {
        if (ConstructorInfo is null)
            return null;

        object invoker = GetSpecializedInvoker();
        if (invoker.GetType() == typeof(Func<object?, object?, object?, object?, object?>))
            return ((Func<object?, object?, object?, object?, object?>)invoker)(arg0, arg1, arg2, arg3);

        return InvokeThreadStatic(ConstructorInfo, arg0, arg1, arg2, arg3);
    }

    public T? Invoke<T>()
    {
        return (T?) Invoke();
    }

    public T? Invoke<T>(params object[] param)
    {
        return (T?) Invoke(param);
    }

    public T? Invoke<T>(object? arg0) => (T?) Invoke(arg0);

    public T? Invoke<T>(object? arg0, object? arg1) => (T?) Invoke(arg0, arg1);

    public T? Invoke<T>(object? arg0, object? arg1, object? arg2) => (T?) Invoke(arg0, arg1, arg2);

    public T? Invoke<T>(object? arg0, object? arg1, object? arg2, object? arg3) => (T?) Invoke(arg0, arg1, arg2, arg3);

    // ---------- invoker builders ----------

    private static bool IsByRefLikeOrByRef(Type type) => type.IsByRef || type.IsByRefLike;

    private static Func<object?, object?> BuildCtorInvoker1(ConstructorInfo ctor, ParameterInfo[] ps)
    {
        ParameterExpression a0 = Expression.Parameter(typeof(object), "a0");
        UnaryExpression arg0 = Expression.Convert(a0, ps[0].ParameterType);
        NewExpression newExpr = Expression.New(ctor, arg0);
        Expression body = Expression.Convert(newExpr, typeof(object));
        return Expression.Lambda<Func<object?, object?>>(body, a0).Compile();
    }

    private static Func<object?, object?, object?> BuildCtorInvoker2(ConstructorInfo ctor, ParameterInfo[] ps)
    {
        ParameterExpression a0 = Expression.Parameter(typeof(object), "a0");
        ParameterExpression a1 = Expression.Parameter(typeof(object), "a1");
        UnaryExpression arg0 = Expression.Convert(a0, ps[0].ParameterType);
        UnaryExpression arg1 = Expression.Convert(a1, ps[1].ParameterType);
        NewExpression newExpr = Expression.New(ctor, arg0, arg1);
        Expression body = Expression.Convert(newExpr, typeof(object));
        return Expression.Lambda<Func<object?, object?, object?>>(body, a0, a1).Compile();
    }

    private static Func<object?, object?, object?, object?> BuildCtorInvoker3(ConstructorInfo ctor, ParameterInfo[] ps)
    {
        ParameterExpression a0 = Expression.Parameter(typeof(object), "a0");
        ParameterExpression a1 = Expression.Parameter(typeof(object), "a1");
        ParameterExpression a2 = Expression.Parameter(typeof(object), "a2");
        UnaryExpression arg0 = Expression.Convert(a0, ps[0].ParameterType);
        UnaryExpression arg1 = Expression.Convert(a1, ps[1].ParameterType);
        UnaryExpression arg2 = Expression.Convert(a2, ps[2].ParameterType);
        NewExpression newExpr = Expression.New(ctor, arg0, arg1, arg2);
        Expression body = Expression.Convert(newExpr, typeof(object));
        return Expression.Lambda<Func<object?, object?, object?, object?>>(body, a0, a1, a2).Compile();
    }

    private static Func<object?, object?, object?, object?, object?> BuildCtorInvoker4(ConstructorInfo ctor, ParameterInfo[] ps)
    {
        ParameterExpression a0 = Expression.Parameter(typeof(object), "a0");
        ParameterExpression a1 = Expression.Parameter(typeof(object), "a1");
        ParameterExpression a2 = Expression.Parameter(typeof(object), "a2");
        ParameterExpression a3 = Expression.Parameter(typeof(object), "a3");
        UnaryExpression arg0 = Expression.Convert(a0, ps[0].ParameterType);
        UnaryExpression arg1 = Expression.Convert(a1, ps[1].ParameterType);
        UnaryExpression arg2 = Expression.Convert(a2, ps[2].ParameterType);
        UnaryExpression arg3 = Expression.Convert(a3, ps[3].ParameterType);
        NewExpression newExpr = Expression.New(ctor, arg0, arg1, arg2, arg3);
        Expression body = Expression.Convert(newExpr, typeof(object));
        return Expression.Lambda<Func<object?, object?, object?, object?, object?>>(body, a0, a1, a2, a3).Compile();
    }
}
