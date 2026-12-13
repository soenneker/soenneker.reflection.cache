using System;
using AwesomeAssertions;
using System.Reflection;
using Soenneker.Reflection.Cache.Methods;
using Soenneker.Reflection.Cache.Tests.Objects;
using Soenneker.Reflection.Cache.Types;

namespace Soenneker.Reflection.Cache.Tests.Methods;

public class GetMethodTests
{
    private readonly ReflectionCache _cache = new();

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public void Long_generic_keys_survive_argument_array_reuse(bool threadSafe)
    {
        var types = new CachedTypes(threadSafe: threadSafe);
        CachedType open = types.GetCachedType(typeof(Func<,,,,,>));
        CachedMethod method = types.GetCachedType(typeof(ClassWithGenericMethod)).GetCachedMethod("SixArguments")!;
        Type[] arguments = [typeof(int), typeof(long), typeof(bool), typeof(string), typeof(decimal), typeof(double)];
        CachedType[] cached = Array.ConvertAll(arguments, type => types.GetCachedType(type));
        CachedType first = open.MakeCachedGenericType(arguments)!;
        CachedMethod firstMethod = method.MakeCachedGenericMethod(cached)!;

        arguments[4] = typeof(short);
        cached[5] = types.GetCachedType(typeof(byte));
        open.MakeCachedGenericType(arguments).Should().NotBeSameAs(first);
        method.MakeCachedGenericMethod(cached).Should().NotBeSameAs(firstMethod);

        cached[5] = types.GetCachedType(typeof(double));
        open.MakeCachedGenericType(cached).Should().BeSameAs(first);
        method.MakeCachedGenericMethod(cached).Should().BeSameAs(firstMethod);
    }

    [Test]
    public void GetMethod_Cache_should_return_methodInfo()
    {
        CachedType result = _cache.GetCachedType(TestType.Locator);

        MethodInfo? methodInfo = result.GetMethod("PublicMethod1");
        methodInfo.Should().NotBeNull();
    }

    [Test]
    public void MakeCachedGenericMethod_should_result()
    {
        CachedType result = _cache.GetCachedType(typeof(ClassWithGenericMethod));
        CachedMethod? method = result.GetCachedMethod("GenericMethod");
        CachedMethod? genericMethod = method!.MakeCachedGenericMethod(_cache.GetCachedType(typeof(int)));
        genericMethod.Should().NotBeNull();
    }
}