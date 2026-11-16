using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// ReSharper disable once InconsistentNaming
public class CSharp15_TTRESG084_TypeMustNotBeAbstractOrClosed
{
   private const string _DIAGNOSTIC_ID = "TTRESG084";

   private const string _HEADER = """

      #nullable enable
      using System;
      using Thinktecture;

      namespace TestNamespace
      {

      """;

   private const string _FOOTER = """

      }
      """ + CSharp15Polyfills.Source;

   private static Task VerifyAsync(string declaration, params DiagnosticResult[] expected)
   {
      return Verifier.VerifyAnalyzerAsync(_HEADER + declaration + _FOOTER, [typeof(AdHocUnionAttribute<,>).Assembly], expected);
   }

   private static DiagnosticResult Expect(int location, string type)
   {
      return Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(location).WithArguments(type, "closed");
   }

   [Fact]
   public async Task Should_trigger_when_keyed_value_object_class_is_closed()
   {
      await VerifyAsync("""
                           [ValueObject<int>]
                           public {|#0:closed|} partial class TestValueObject;
                        """,
                        Expect(0, "TestValueObject"));
   }

   [Fact]
   public async Task Should_trigger_when_complex_value_object_class_is_closed()
   {
      await VerifyAsync("""
                           [ComplexValueObject]
                           public {|#0:closed|} partial class TestValueObject
                           {
                              public int Property { get; }
                           }
                        """,
                        Expect(0, "TestValueObject"));
   }

   [Fact]
   public async Task Should_trigger_when_ad_hoc_union_class_is_closed()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>]
                           public {|#0:closed|} partial class TestUnion;
                        """,
                        Expect(0, "TestUnion"));
   }

   [Fact]
   public async Task Should_trigger_when_smart_enum_without_derived_types_is_closed()
   {
      await VerifyAsync("""
                           [SmartEnum<int>]
                           public {|#0:closed|} partial class TestEnum
                           {
                              public static readonly TestEnum Item1 = default!;
                           }
                        """,
                        Expect(0, "TestEnum"));
   }

   [Fact]
   public async Task Should_trigger_when_keyless_smart_enum_without_derived_types_is_closed()
   {
      await VerifyAsync("""
                           [SmartEnum]
                           public {|#0:closed|} partial class TestEnum
                           {
                              public static readonly TestEnum Item1 = default!;
                           }
                        """,
                        Expect(0, "TestEnum"));
   }

   [Fact]
   public async Task Should_trigger_on_closed_modifier_of_second_declaration()
   {
      await VerifyAsync("""
                           [ValueObject<int>]
                           public partial class TestValueObject;

                           public {|#0:closed|} partial class TestValueObject;
                        """,
                        Expect(0, "TestValueObject"));
   }

   [Fact]
   public async Task Should_trigger_when_closed_is_not_the_first_modifier()
   {
      await VerifyAsync("""
                           public partial class Outer
                           {
                              [ComplexValueObject]
                              private protected {|#0:closed|} partial class TestValueObject
                              {
                                 public int Property { get; }
                              }
                           }
                        """,
                        Expect(0, "TestValueObject"));
   }

   [Fact]
   public async Task Should_not_trigger_when_smart_enum_with_derived_types_is_closed()
   {
      await VerifyAsync("""
                           [SmartEnum<int>]
                           public closed partial class TestEnum
                           {
                              public static readonly TestEnum Item1 = default!;

                              private sealed class Derived : TestEnum;

                              private closed class Intermediate : TestEnum
                              {
                                 public sealed class Leaf : Intermediate;
                              }
                           }
                        """);
   }

   [Fact]
   public async Task Should_not_trigger_when_type_with_object_factory_only_is_closed()
   {
      await VerifyAsync("""
                           [ObjectFactory<string>]
                           public closed partial class TestClass
                           {
                              public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestClass? item)
                              {
                                 item = null;
                                 return null;
                              }
                           }
                        """);
   }

   [Fact]
   public async Task Should_not_trigger_when_struct_has_closed_modifier()
   {
      await VerifyAsync("""
                           [ValueObject<int>]
                           public closed partial struct {|#0:TestValueObject|};
                        """,
                        DiagnosticResult.CompilerError("CS0106").WithLocation(0).WithArguments("closed"));
   }

   [Fact]
   public async Task Should_not_trigger_when_smart_enum_is_nested_in_closed_class()
   {
      await VerifyAsync("""
                           public closed partial class Outer
                           {
                              [SmartEnum<int>]
                              public partial class TestEnum
                              {
                                 public static readonly TestEnum Item1 = default!;
                              }
                           }
                        """);
   }
}
