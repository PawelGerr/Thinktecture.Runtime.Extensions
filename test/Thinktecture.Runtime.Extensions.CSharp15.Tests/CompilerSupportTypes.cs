#if !NET11_0_OR_GREATER
// The C# 15 compiler binds a union declaration and a closed type only when these types exist. .NET 11 ships them.
// The types stay internal, because a public copy would conflict with the types of .NET 11 in a referencing assembly.
namespace System.Runtime.CompilerServices;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
internal sealed class UnionAttribute : Attribute;

internal interface IUnion
{
   object? Value { get; }
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
internal sealed class IsClosedTypeAttribute : Attribute
{
   public Type[]? DerivedTypes { get; set; }
}
#endif
