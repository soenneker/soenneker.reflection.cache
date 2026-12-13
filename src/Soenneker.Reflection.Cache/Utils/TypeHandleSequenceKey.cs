using System;
using System.Runtime.CompilerServices;
using Soenneker.Reflection.Cache.Types;

namespace Soenneker.Reflection.Cache.Utils;

/// <summary>
/// A small, allocation-minimizing, collision-free key for a sequence of type arguments.
/// Stores the first 4 <see cref="RuntimeTypeHandle"/> values inline; spills the remainder to an array.
/// </summary>
internal readonly struct TypeHandleSequenceKey : IEquatable<TypeHandleSequenceKey>
{
    private readonly int _length;
    private readonly RuntimeTypeHandle _h0;
    private readonly RuntimeTypeHandle _h1;
    private readonly RuntimeTypeHandle _h2;
    private readonly RuntimeTypeHandle _h3;
    private readonly Array? _rest;
    private readonly int _hash;

    private TypeHandleSequenceKey(int length, RuntimeTypeHandle h0, RuntimeTypeHandle h1, RuntimeTypeHandle h2, RuntimeTypeHandle h3,
        Array? rest, int hash)
    {
        _length = length;
        _h0 = h0;
        _h1 = h1;
        _h2 = h2;
        _h3 = h3;
        _rest = rest;
        _hash = hash;
    }

    // Large lookup keys borrow the input only for the synchronous lookup. Snapshot the
    // remaining handles before inserting a key into either dictionary.
    public static TypeHandleSequenceKey ForLookup(Type[] types)
    {
        ArgumentNullException.ThrowIfNull(types);
        return types.Length switch
        {
            0 => default,
            1 => From1(types[0].TypeHandle),
            2 => From2(types[0].TypeHandle, types[1].TypeHandle),
            3 => From3(types[0].TypeHandle, types[1].TypeHandle, types[2].TypeHandle),
            4 => From4(types[0].TypeHandle, types[1].TypeHandle, types[2].TypeHandle, types[3].TypeHandle),
            _ => LongKey(types.Length, types[0].TypeHandle, types[1].TypeHandle, types[2].TypeHandle, types[3].TypeHandle, types)
        };
    }

    public static TypeHandleSequenceKey ForLookup(CachedType[] types)
    {
        ArgumentNullException.ThrowIfNull(types);
        return types.Length switch
        {
            0 => default,
            1 => From1(types[0].Type!.TypeHandle),
            2 => From2(types[0].Type!.TypeHandle, types[1].Type!.TypeHandle),
            3 => From3(types[0].Type!.TypeHandle, types[1].Type!.TypeHandle, types[2].Type!.TypeHandle),
            4 => From4(types[0].Type!.TypeHandle, types[1].Type!.TypeHandle, types[2].Type!.TypeHandle, types[3].Type!.TypeHandle),
            _ => LongKey(types.Length, types[0].Type!.TypeHandle, types[1].Type!.TypeHandle, types[2].Type!.TypeHandle, types[3].Type!.TypeHandle, types)
        };
    }

    private static TypeHandleSequenceKey LongKey(int length, RuntimeTypeHandle h0, RuntimeTypeHandle h1,
        RuntimeTypeHandle h2, RuntimeTypeHandle h3, Array types)
    {
        var hash = new HashCode();
        hash.Add(length);
        hash.Add(h0);
        hash.Add(h1);
        hash.Add(h2);
        hash.Add(h3);
        for (int i = 4; i < length; i++)
            hash.Add(GetHandle(types, i));

        return new TypeHandleSequenceKey(length, h0, h1, h2, h3, types, hash.ToHashCode());
    }

    private static RuntimeTypeHandle GetHandle(Array types, int index) => types switch
    {
        RuntimeTypeHandle[] handles => handles[index - 4],
        Type[] raw => raw[index].TypeHandle,
        _ => ((CachedType[])types)[index].Type!.TypeHandle
    };

    public TypeHandleSequenceKey Snapshot()
    {
        if (_rest == null || _rest is RuntimeTypeHandle[])
            return this;

        var handles = new RuntimeTypeHandle[_length - 4];
        for (int i = 4; i < _length; i++)
            handles[i - 4] = GetHandle(_rest, i);
        return new TypeHandleSequenceKey(_length, _h0, _h1, _h2, _h3, handles, _hash);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TypeHandleSequenceKey From1(RuntimeTypeHandle h0)
    {
        return new TypeHandleSequenceKey(1, h0, default, default, default, null, HashCode.Combine(1, h0));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TypeHandleSequenceKey From2(RuntimeTypeHandle h0, RuntimeTypeHandle h1)
    {
        return new TypeHandleSequenceKey(2, h0, h1, default, default, null, HashCode.Combine(2, h0, h1));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TypeHandleSequenceKey From3(RuntimeTypeHandle h0, RuntimeTypeHandle h1, RuntimeTypeHandle h2)
    {
        return new TypeHandleSequenceKey(3, h0, h1, h2, default, null, HashCode.Combine(3, h0, h1, h2));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TypeHandleSequenceKey From4(RuntimeTypeHandle h0, RuntimeTypeHandle h1, RuntimeTypeHandle h2, RuntimeTypeHandle h3)
    {
        return new TypeHandleSequenceKey(4, h0, h1, h2, h3, null, HashCode.Combine(4, h0, h1, h2, h3));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(TypeHandleSequenceKey other)
    {
        if (_length != other._length)
            return false;

        if (_hash != other._hash)
            return false;

        // RuntimeTypeHandle doesn't provide unambiguous ==/!= operators across TFMs; use Equals.
        if (!_h0.Equals(other._h0) || !_h1.Equals(other._h1) || !_h2.Equals(other._h2) || !_h3.Equals(other._h3))
            return false;

        // length <= 4 => nothing spilled
        if (_length <= 4)
            return true;

        for (int i = 4; i < _length; i++)
            if (!GetHandle(_rest!, i).Equals(GetHandle(other._rest!, i)))
                return false;

        return true;
    }

    public override bool Equals(object? obj) => obj is TypeHandleSequenceKey other && Equals(other);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode() => _hash;
}

