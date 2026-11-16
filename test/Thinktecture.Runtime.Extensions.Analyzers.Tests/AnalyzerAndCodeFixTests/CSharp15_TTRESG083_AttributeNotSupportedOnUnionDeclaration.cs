using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// ReSharper disable once InconsistentNaming
public class CSharp15_TTRESG083_AttributeNotSupportedOnUnionDeclaration
{
   private const string _DIAGNOSTIC_ID = "TTRESG083";
   private const string _CLASS = "a partial class";
   private const string _CLASS_OR_STRUCT = "a partial class or a partial struct";

   private const string _HEADER = """

      #nullable enable
      using System;
      using Thinktecture;

      namespace TestNamespace
      {
         public sealed record Cat(string Name);
         public sealed record Dog(string Name);

      """;

   private const string _FOOTER = """

      }
      """ + CSharp15Polyfills.Source;

   private static Task VerifyAsync(string declaration, params DiagnosticResult[] expected)
   {
      return Verifier.VerifyAnalyzerAsync(_HEADER + declaration + _FOOTER, [typeof(AdHocUnionAttribute<,>).Assembly], expected);
   }

   private static DiagnosticResult Expect(int location, string attribute, string type, string supportedDeclaration)
   {
      return Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(location).WithArguments(attribute, type, supportedDeclaration);
   }

   [Fact]
   public async Task Should_trigger_when_generic_union_attribute_is_on_union_declaration()
   {
      await VerifyAsync("""
                           [{|#0:AdHocUnion<Cat, Dog>|}]
                           public partial union Pet(Cat, Dog);
                        """,
                        Expect(0, "AdHocUnionAttribute<Cat, Dog>", "Pet", _CLASS_OR_STRUCT));
   }

   [Fact]
   public async Task Should_trigger_when_ad_hoc_union_attribute_is_on_union_declaration()
   {
      await VerifyAsync("""
                           [{|#0:AdHocUnion(typeof(Cat), typeof(Dog))|}]
                           public partial union Pet(Cat, Dog);
                        """,
                        Expect(0, "AdHocUnionAttribute", "Pet", _CLASS_OR_STRUCT));
   }

   [Fact]
   public async Task Should_trigger_without_analysis_error_when_keyed_value_object_attribute_is_on_union_declaration()
   {
      await VerifyAsync("""
                           [{|#0:ValueObject<int>|}]
                           public partial union Pet(Cat, Dog);
                        """,
                        Expect(0, "ValueObjectAttribute<int>", "Pet", _CLASS_OR_STRUCT));
   }

   [Fact]
   public async Task Should_trigger_without_analysis_error_when_complex_value_object_attribute_is_on_union_declaration()
   {
      await VerifyAsync("""
                           [{|#0:ComplexValueObject|}]
                           public partial union Pet(Cat, Dog);
                        """,
                        Expect(0, "ComplexValueObjectAttribute", "Pet", _CLASS_OR_STRUCT));
   }

   [Fact]
   public async Task Should_trigger_when_object_factory_attribute_is_on_union_declaration()
   {
      await VerifyAsync("""
                           [{|#0:ObjectFactory<string>(UseForSerialization = SerializationFrameworks.All)|}]
                           public partial union Pet(Cat, Dog)
                           {
                              public static ValidationError? Validate(string? value, IFormatProvider? provider, out Pet item)
                              {
                                 item = new Cat(value ?? "");
                                 return null;
                              }

                              public string ToValue() => "cat";
                           }
                        """,
                        Expect(0, "ObjectFactoryAttribute<string>", "Pet", _CLASS_OR_STRUCT));
   }

   [Fact]
   public async Task Should_trigger_next_to_CS0592_when_keyless_smart_enum_attribute_is_on_union_declaration()
   {
      await VerifyAsync("""
                           [{|#0:SmartEnum|}]
                           public partial union Pet(Cat, Dog);
                        """,
                        Expect(0, "SmartEnumAttribute", "Pet", _CLASS),
                        DiagnosticResult.CompilerError("CS0592").WithLocation(0));
   }

   [Fact]
   public async Task Should_trigger_next_to_CS0592_when_keyed_smart_enum_attribute_is_on_union_declaration()
   {
      await VerifyAsync("""
                           [{|#0:SmartEnum<int>|}]
                           public partial union Pet(Cat, Dog);
                        """,
                        Expect(0, "SmartEnumAttribute<int>", "Pet", _CLASS),
                        DiagnosticResult.CompilerError("CS0592").WithLocation(0));
   }

   [Fact]
   public async Task Should_trigger_next_to_CS0592_when_regular_union_attribute_is_on_union_declaration()
   {
      await VerifyAsync("""
                           [{|#0:Union|}]
                           public partial union Pet(Cat, Dog);
                        """,
                        Expect(0, "UnionAttribute", "Pet", _CLASS),
                        DiagnosticResult.CompilerError("CS0592").WithLocation(0));
   }

   [Fact]
   public async Task Should_trigger_next_to_CS0592_when_RegularUnionAttribute_is_on_union_declaration()
   {
      await VerifyAsync("""
                           [{|#0:RegularUnion|}]
                           public partial union Pet(Cat, Dog);
                        """,
                        Expect(0, "RegularUnionAttribute", "Pet", _CLASS),
                        DiagnosticResult.CompilerError("CS0592").WithLocation(0));
   }

   [Fact]
   public async Task Should_trigger_for_each_attribute_when_union_declaration_has_attributes_of_different_kinds()
   {
      await VerifyAsync("""
                           [{|#0:AdHocUnion<Cat, Dog>|}]
                           [{|#1:ObjectFactory<string>|}]
                           public partial union Pet(Cat, Dog)
                           {
                              public static ValidationError? Validate(string? value, IFormatProvider? provider, out Pet item)
                              {
                                 item = new Cat(value ?? "");
                                 return null;
                              }
                           }
                        """,
                        Expect(0, "AdHocUnionAttribute<Cat, Dog>", "Pet", _CLASS_OR_STRUCT),
                        Expect(1, "ObjectFactoryAttribute<string>", "Pet", _CLASS_OR_STRUCT));
   }

   [Fact]
   public async Task Should_trigger_for_each_attribute_when_union_declaration_has_two_attributes_of_same_kind()
   {
      await VerifyAsync("""
                           [{|#0:AdHocUnion<Cat, Dog>|}]
                           [{|#1:AdHocUnion(typeof(Cat), typeof(Dog))|}]
                           public partial union Pet(Cat, Dog);
                        """,
                        Expect(0, "AdHocUnionAttribute<Cat, Dog>", "Pet", _CLASS_OR_STRUCT),
                        Expect(1, "AdHocUnionAttribute", "Pet", _CLASS_OR_STRUCT));
   }

   [Fact]
   public async Task Should_trigger_without_TTRESG006_when_union_declaration_is_not_partial()
   {
      await VerifyAsync("""
                           [{|#0:AdHocUnion<Cat, Dog>|}]
                           public union Pet(Cat, Dog);
                        """,
                        Expect(0, "AdHocUnionAttribute<Cat, Dog>", "Pet", _CLASS_OR_STRUCT));
   }

   [Fact]
   public async Task Should_trigger_when_attribute_is_on_second_part_of_union_declaration()
   {
      await VerifyAsync("""
                           public partial union Pet(Cat, Dog);

                           [{|#0:AdHocUnion<Cat, Dog>|}]
                           public partial union Pet
                           {
                           }
                        """,
                        Expect(0, "AdHocUnionAttribute<Cat, Dog>", "Pet", _CLASS_OR_STRUCT));
   }

   [Fact]
   public async Task Should_trigger_when_union_declaration_is_generic()
   {
      await VerifyAsync("""
                           [{|#0:AdHocUnion<TypeParamRef1, Dog>|}]
                           public partial union Pet<T>(T, Dog);
                        """,
                        Expect(0, "AdHocUnionAttribute<TypeParamRef1, Dog>", "Pet<T>", _CLASS_OR_STRUCT));
   }

   [Fact]
   public async Task Should_not_trigger_when_struct_union_has_the_union_attribute_of_dotnet()
   {
      // The struct is a valid ad hoc union that opts in to the union pattern of C# 15. It is not a 'union' declaration.
      // The compiler errors appear only because an analyzer test does not run the source generator.
      await VerifyAsync("""
                           [AdHocUnion<Cat, Dog>]
                           [System.Runtime.CompilerServices.Union]
                           public partial struct {|#0:OptInPet|};
                        """,
                        DiagnosticResult.CompilerError("CS9385").WithLocation(0),
                        DiagnosticResult.CompilerError("CS9386").WithLocation(0));
   }

   [Fact]
   public async Task Should_not_trigger_when_attribute_is_on_type_nested_in_union_declaration()
   {
      // The attribute is on a struct. The union declaration is only the containing type.
      await VerifyAsync("""
                           public partial union Pet(Cat, Dog)
                           {
                              [ValueObject<int>]
                              public partial struct Age;
                           }
                        """);
   }

   // The source of this test uses the generic UnionAttribute on purpose.
   [Fact]
   public async Task Should_trigger_when_generic_UnionAttribute_is_on_union_declaration()
   {
      // TTRESG1002 is not reported, because the analyzer skips all other rules for a union declaration.
      await VerifyAsync("""
                           [{|#0:Union<Cat, Dog>|}]
                           public partial union Pet(Cat, Dog);
                        """,
                        Expect(0, "UnionAttribute<Cat, Dog>", "Pet", _CLASS_OR_STRUCT));
   }
}
