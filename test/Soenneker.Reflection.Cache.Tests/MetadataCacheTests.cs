using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using AwesomeAssertions;
using Soenneker.Reflection.Cache.Arguments;
using Soenneker.Reflection.Cache.Attributes;
using Soenneker.Reflection.Cache.Constructors;
using Soenneker.Reflection.Cache.Fields;
using Soenneker.Reflection.Cache.Interfaces;
using Soenneker.Reflection.Cache.Members;
using Soenneker.Reflection.Cache.Methods;
using Soenneker.Reflection.Cache.Properties;
using Soenneker.Reflection.Cache.Types;

namespace Soenneker.Reflection.Cache.Tests;

[Description("Metadata")]
public sealed class MetadataCacheTests
{
    [Test]
    [Description("Empty tables")]
    public void Empty_tables_allow_misses_and_return_empty_arrays()
    {
        var types = new CachedTypes();
        types.Options.MemberFlags = 0;
        CachedType type = types.GetCachedType(typeof(object));

        var fields = new CachedFields(type, types);
        fields.GetCachedFields().Should().BeEmpty();
        fields.GetField("missing").Should().BeNull();

        var properties = new CachedProperties(type, types);
        properties.GetCachedProperties().Should().BeEmpty();
        properties.GetProperty("missing").Should().BeNull();

        var interfaces = new CachedInterfaces(type, types);
        interfaces.GetCachedInterfaces().Should().BeEmpty();
        interfaces.GetInterface("missing").Should().BeNull();

        new CachedGenericArguments(type, types).GetCachedGenericArguments().Should().BeEmpty();
        new CachedMembers(type, types).GetCachedMembers().Should().BeEmpty();
    }

    [Test]
    public void Attribute_cache_publishes_one_array_for_concurrent_readers()
    {
        var types = new CachedTypes();
        var cache = new CachedCustomAttributes(types.GetCachedType(typeof(MetadataCacheTests)), types);
        var results = new CachedAttribute[64][];
        Parallel.For(0, results.Length, i => results[i] = cache.GetCachedCustomAttributes());

        CachedAttribute[] cached = cache.GetCachedCustomAttributes();
        results.All(result => ReferenceEquals(result, cached)).Should().BeTrue();
        cached.Select(attribute => attribute.Attribute).SequenceEqual(cache.GetCustomAttributes()).Should().BeTrue();
        cache.GetCachedCustomAttribute<DescriptionAttribute>().Should().NotBeNull();
        cache.GetCachedCustomAttribute<DescriptionAttribute>(inherit: false).Should().NotBeNull();
    }

    [Test]
    public void Attribute_cache_handles_members_methods_and_empty_constructors()
    {
        var types = new CachedTypes(threadSafe: false);
        MethodInfo method = typeof(MetadataCacheTests).GetMethod(nameof(Empty_tables_allow_misses_and_return_empty_arrays))!;
        var memberCache = new CachedCustomAttributes(new CachedMember(method, types, false), types, false);
        var methodCache = new CachedCustomAttributes(new CachedMethod(method, types, false), types, false);

        memberCache.GetCachedCustomAttribute<DescriptionAttribute>().Should().NotBeNull();
        methodCache.GetCachedCustomAttribute<DescriptionAttribute>(inherit: false).Should().NotBeNull();

        var ctor = new CachedConstructor(typeof(MetadataCacheTests).GetConstructor(Type.EmptyTypes), types, false);
        var ctorCache = new CachedCustomAttributes(ctor, types, false);
        ctorCache.GetCachedCustomAttributes().Should().BeEmpty();
        ctorCache.GetCachedCustomAttribute<DescriptionAttribute>(inherit: false).Should().BeNull();
    }
}
