using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// ReSharper disable once InconsistentNaming
public class TTRESG084_TypeMustNotBeAbstractOrClosed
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
      """;

   private static Task VerifyAsync(string declaration, params DiagnosticResult[] expected)
   {
      return Verifier.VerifyAnalyzerAsync(_HEADER + declaration + _FOOTER, [typeof(AdHocUnionAttribute<,>).Assembly], expected);
   }

   private static DiagnosticResult Expect(int location, string type, string modifier = "abstract")
   {
      return Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(location).WithArguments(type, modifier);
   }

   [Fact]
   public async Task Should_trigger_when_keyed_value_object_class_is_abstract()
   {
      await VerifyAsync("""
                           [ValueObject<int>]
                           public {|#0:abstract|} partial class TestValueObject;
                        """,
                        Expect(0, "TestValueObject"));
   }

   [Fact]
   public async Task Should_trigger_when_complex_value_object_class_is_abstract()
   {
      await VerifyAsync("""
                           [ComplexValueObject]
                           public {|#0:abstract|} partial class TestValueObject
                           {
                              public int Property { get; }
                           }
                        """,
                        Expect(0, "TestValueObject"));
   }

   [Fact]
   public async Task Should_trigger_when_ad_hoc_union_class_is_abstract()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>]
                           public {|#0:abstract|} partial class TestUnion;
                        """,
                        Expect(0, "TestUnion"));
   }

   [Fact]
   public async Task Should_trigger_when_ad_hoc_union_class_with_non_generic_attribute_is_abstract()
   {
      await VerifyAsync("""
                           [AdHocUnion(typeof(int), typeof(string))]
                           public {|#0:abstract|} partial class TestUnion;
                        """,
                        Expect(0, "TestUnion"));
   }

   [Fact]
   public async Task Should_trigger_when_smart_enum_without_derived_types_is_abstract()
   {
      await VerifyAsync("""
                           [SmartEnum<int>]
                           public {|#0:abstract|} partial class TestEnum
                           {
                              public static readonly TestEnum Item1 = default!;
                           }
                        """,
                        Expect(0, "TestEnum"));
   }

   [Fact]
   public async Task Should_trigger_when_keyless_smart_enum_without_derived_types_is_abstract()
   {
      await VerifyAsync("""
                           [SmartEnum]
                           public {|#0:abstract|} partial class TestEnum
                           {
                              public static readonly TestEnum Item1 = default!;
                           }
                        """,
                        Expect(0, "TestEnum"));
   }

   [Fact]
   public async Task Should_trigger_once_on_first_modifier_when_all_declarations_are_abstract()
   {
      await VerifyAsync("""
                           [ValueObject<int>]
                           public {|#0:abstract|} partial class TestValueObject;

                           public abstract partial class TestValueObject;
                        """,
                        Expect(0, "TestValueObject"));
   }

   [Fact]
   public async Task Should_trigger_on_modifier_of_the_declaration_that_has_it()
   {
      await VerifyAsync("""
                           [ValueObject<int>]
                           public partial class TestValueObject;

                           public {|#0:abstract|} partial class TestValueObject;
                        """,
                        Expect(0, "TestValueObject"));
   }

   [Fact]
   public async Task Should_trigger_when_type_is_nested_and_generic()
   {
      await VerifyAsync("""
                           public partial class Outer
                           {
                              [AdHocUnion<TypeParamRef1, string>]
                              private protected {|#0:abstract|} partial class TestUnion<T>
                                 where T : notnull;
                           }
                        """,
                        Expect(0, "TestUnion<T>"));
   }

   [Fact]
   public async Task Should_not_trigger_when_smart_enum_with_derived_types_is_abstract()
   {
      await VerifyAsync("""
                           [SmartEnum<int>]
                           public abstract partial class TestEnum
                           {
                              public static readonly TestEnum Item1 = default!;

                              private sealed class Derived : TestEnum;
                           }
                        """);
   }

   [Fact]
   public async Task Should_not_trigger_when_only_derived_type_of_abstract_smart_enum_is_generic()
   {
      await VerifyAsync("""
                           [SmartEnum<int>]
                           public abstract partial class TestEnum
                           {
                              public static readonly TestEnum Item1 = default!;

                              private sealed class Derived<T> : TestEnum;
                           }
                        """);
   }

   [Fact]
   public async Task Should_not_trigger_when_regular_union_is_abstract()
   {
      await VerifyAsync("""
                           [RegularUnion]
                           public abstract partial class TestUnion
                           {
                              private TestUnion()
                              {
                              }

                              public sealed class First : TestUnion;
                           }
                        """);
   }

   [Fact]
   public async Task Should_not_trigger_when_type_with_object_factory_only_is_abstract()
   {
      await VerifyAsync("""
                           [ObjectFactory<string>]
                           public abstract partial class TestClass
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
   public async Task Should_not_trigger_when_types_are_not_abstract()
   {
      await VerifyAsync("""
                           [ValueObject<int>]
                           public partial class TestValueObject;

                           [ValueObject<int>]
                           public partial struct TestStructValueObject;

                           [ComplexValueObject]
                           public sealed partial class TestComplexValueObject;

                           [AdHocUnion<int, string>]
                           public partial class TestUnion;

                           [SmartEnum<int>]
                           public partial class TestEnum
                           {
                              public static readonly TestEnum Item1 = default!;
                           }
                        """);
   }

   [Fact]
   public async Task Should_report_TTRESG004_only_when_value_object_is_abstract_record()
   {
      await VerifyAsync("""
                           [ValueObject<int>]
                           public abstract partial record {|#0:TestValueObject|};
                        """,
                        Verifier.Diagnostic("TTRESG004").WithLocation(0).WithArguments("TestValueObject"));
   }
}
