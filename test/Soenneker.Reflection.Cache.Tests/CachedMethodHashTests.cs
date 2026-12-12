using System;
using Soenneker.Reflection.Cache.Extensions;
using Soenneker.Reflection.Cache.Methods;
using Soenneker.Reflection.Cache.Types;

namespace Soenneker.Reflection.Cache.Tests;

public sealed class CachedMethodHashTests
{
    [Test]
    public void MissingMetadataIsDistinctFromAParameterlessMethod()
    {
        var types = new CachedTypes();
        var present = new CachedMethod(typeof(object).GetMethod(nameof(ToString), Type.EmptyTypes), types);
        _ = present.ToHashKey();
        try
        {
            _ = new CachedMethod(null, types).ToHashKey();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException("Missing metadata produced a hash.");
    }
}
