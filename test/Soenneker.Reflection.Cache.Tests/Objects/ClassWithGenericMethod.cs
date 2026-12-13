namespace Soenneker.Reflection.Cache.Tests.Objects;

public class ClassWithGenericMethod
{
    public T6 SixArguments<T1, T2, T3, T4, T5, T6>() => default!;

    public T GenericMethod<T>()
    {
        return default!;
    }
}