using System;
using System.Reflection;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Soenneker.Reflection.Cache.Constructors;
using Soenneker.Reflection.Cache.Methods;
using Soenneker.Reflection.Cache.Types;

namespace Soenneker.Reflection.Cache.Tests;

public sealed class SpecializedInvokerTests
{
    [Test]
    public void Overload_groups_keep_reflection_order_and_prefer_a_parameterless_method()
    {
        var types = new CachedTypes();
        var methods = new CachedMethods(types.GetCachedType(typeof(string)), types);
        MethodInfo[] reflected = typeof(string).GetMethods(types.Options.MethodFlags);
        foreach (var group in reflected.GroupBy(method => method.Name))
        {
            MethodInfo expected = group.FirstOrDefault(method => method.GetParameters().Length == 0) ?? group.First();
            methods.GetMethod(group.Key).Should().BeSameAs(expected);
        }
    }

    [Test]
    public void Wrong_constructor_arity_does_not_affect_the_cached_delegate()
    {
        var ctor = new CachedConstructor(typeof(string).GetConstructor([typeof(char), typeof(int)]), new CachedTypes());
        Action wrong = () => ctor.Invoke('a');
        wrong.Should().Throw<TargetParameterCountException>();
        ctor.Invoke('x', 3).Should().Be("xxx");
        wrong.Should().Throw<TargetParameterCountException>();
        ctor.Invoke('y', 2).Should().Be("yy");
    }

    [Test]
    public void Concurrent_method_calls_share_a_four_argument_delegate()
    {
        var method = new CachedMethod(typeof(string).GetMethod(nameof(string.Concat),
            [typeof(string), typeof(string), typeof(string), typeof(string)]), new CachedTypes());

        Parallel.For(0, 64, _ => method.Invoke(null!, "a", "b", "c", "d").Should().Be("abcd"));
    }

    [Test]
    public void By_ref_parameters_still_use_reflection()
    {
        var method = new CachedMethod(typeof(int).GetMethod(nameof(int.TryParse), [typeof(string), typeof(int).MakeByRefType()]), new CachedTypes());
        method.Invoke(null!, "42", 0).Should().Be(true);
        object[] args = ["43", 0];
        method.Invoke(null!, args).Should().Be(true);
        args[1].Should().Be(43);
    }
}
