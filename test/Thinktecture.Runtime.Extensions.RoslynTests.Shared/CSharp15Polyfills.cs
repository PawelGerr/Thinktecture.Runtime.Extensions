// ReSharper disable once CheckNamespace
namespace Thinktecture;

/// <summary>
/// The C# 15 compiler binds a <c>union</c> declaration and a <c>closed</c> type only when these types exist.
/// .NET 11 ships them. The reference assemblies of the test compilations (.NET 9, <c>TestReferenceAssemblies</c>) do not contain them.
/// A test source that uses C# 15 syntax appends <see cref="Source"/>.
/// </summary>
public static class CSharp15Polyfills
{
   public const string Source = """

      #nullable enable
      namespace System.Runtime.CompilerServices
      {
         [global::System.AttributeUsage(global::System.AttributeTargets.Class | global::System.AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
         internal sealed class UnionAttribute : global::System.Attribute;

         internal interface IUnion
         {
            object? Value { get; }
         }

         [global::System.AttributeUsage(global::System.AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
         internal sealed class IsClosedTypeAttribute : global::System.Attribute
         {
            public global::System.Type[]? DerivedTypes { get; set; }
         }
      }
      """;
}
