using System.Linq;
using MessagePack;
using Newtonsoft.Json;
using Thinktecture.CodeAnalysis.AdHocUnions;
using Thinktecture.CodeAnalysis.ObjectFactories;
using Thinktecture.CodeAnalysis.RegularUnions;
using Thinktecture.CodeAnalysis.SmartEnums;
using Thinktecture.CodeAnalysis.ValueObjects;
using Thinktecture.Formatters;
using Thinktecture.Json;
using Thinktecture.Text.Json.Serialization;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

// 'GetGeneratedOutputs' fails when the generated code does not compile. A containing union that is rendered
// as 'partial struct' is compiler error CS0261, so each test also proves that the output compiles.
public class CSharp15NestedInUnionSourceGeneratorTests : SourceGeneratorTestsBase
{
   private const string _ALL_KINDS = """
      #nullable enable
      using System;
      using Thinktecture;

      namespace Thinktecture.Tests
      {
         public sealed record Cat(string Name);
         public sealed record Dog(string Name);

         public partial union NativePet(Cat, Dog)
         {
            [SmartEnum<int>]
            public partial class Kind
            {
               public static readonly Kind A = new(1);
               public static readonly Kind B = new(2);
            }

            [ValueObject<int>]
            public partial struct Age;

            [ComplexValueObject]
            public partial class Boundary
            {
               public int Lower { get; }
               public int Upper { get; }
            }

            [AdHocUnion<string, int>]
            public partial class TextOrNumber;

            [RegularUnion]
            public abstract partial record Result
            {
               public sealed record Ok : Result;
               public sealed record Failure(string Error) : Result;
            }

            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.All)]
            public partial class Custom
            {
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out Custom? item)
               {
                  item = ReferenceEquals(value, null) ? null : new Custom();
                  return null;
               }

               public string ToValue() => "";
            }
         }
      }
      """ + CSharp15Polyfills.Source;

   public CSharp15NestedInUnionSourceGeneratorTests(ITestOutputHelper output)
      : base(output, 37_000)
   {
   }

   [Fact]
   public void Should_render_partial_union_when_value_objects_are_nested_in_union_declaration()
   {
      var outputs = GetGeneratedOutputs<ValueObjectSourceGenerator>(_ALL_KINDS,
                                                                    typeof(ComplexValueObjectAttribute).Assembly,
                                                                    typeof(ThinktectureJsonConverterFactory).Assembly,
                                                                    typeof(ThinktectureNewtonsoftJsonConverterFactory).Assembly,
                                                                    typeof(JsonToken).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      outputs.Keys.Should().Contain(k => k.Contains("Thinktecture.Tests.NativePet.Age.ValueObject.g.cs"))
             .And.Contain(k => k.Contains("Thinktecture.Tests.NativePet.Age.Json.g.cs"))
             .And.Contain(k => k.Contains("Thinktecture.Tests.NativePet.Age.NewtonsoftJson.g.cs"))
             .And.Contain(k => k.Contains("Thinktecture.Tests.NativePet.Age.MessagePack.g.cs"))
             .And.Contain(k => k.Contains("Thinktecture.Tests.NativePet.Boundary.ComplexValueObject.g.cs"))
             .And.Contain(k => k.Contains("Thinktecture.Tests.NativePet.Boundary.Json.g.cs"));
      AssertContainingUnion(outputs.Values, "NativePet");
   }

   [Fact]
   public void Should_render_partial_union_when_smart_enum_is_nested_in_union_declaration()
   {
      var outputs = GetGeneratedOutputs<SmartEnumSourceGenerator>(_ALL_KINDS,
                                                                  typeof(ComplexValueObjectAttribute).Assembly,
                                                                  typeof(ThinktectureJsonConverterFactory).Assembly,
                                                                  typeof(ThinktectureNewtonsoftJsonConverterFactory).Assembly,
                                                                  typeof(JsonToken).Assembly,
                                                                  typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                  typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      outputs.Keys.Should().Contain(k => k.Contains("Thinktecture.Tests.NativePet.Kind.SmartEnum.g.cs"))
             .And.Contain(k => k.Contains("Thinktecture.Tests.NativePet.Kind.Json.g.cs"));
      AssertContainingUnion(outputs.Values, "NativePet");
   }

   [Fact]
   public void Should_render_partial_union_when_ad_hoc_union_is_nested_in_union_declaration()
   {
      var outputs = GetGeneratedOutputs<AdHocUnionSourceGenerator>(_ALL_KINDS, typeof(ComplexValueObjectAttribute).Assembly);

      outputs.Should().ContainSingle().Which.Key.Should().Contain("Thinktecture.Tests.NativePet.TextOrNumber.AdHocUnion.g.cs");
      AssertContainingUnion(outputs.Values, "NativePet");
   }

   [Fact]
   public void Should_render_partial_union_when_regular_union_is_nested_in_union_declaration()
   {
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(_ALL_KINDS, typeof(ComplexValueObjectAttribute).Assembly);

      outputs.Should().ContainSingle().Which.Key.Should().Contain("Thinktecture.Tests.NativePet.Result.RegularUnion.g.cs");
      AssertContainingUnion(outputs.Values, "NativePet");
   }

   [Fact]
   public void Should_render_partial_union_when_object_factory_type_is_nested_in_union_declaration()
   {
      var outputs = GetGeneratedOutputs<ObjectFactorySourceGenerator>(_ALL_KINDS,
                                                                      typeof(ComplexValueObjectAttribute).Assembly,
                                                                      typeof(ThinktectureJsonConverterFactory).Assembly,
                                                                      typeof(ThinktectureNewtonsoftJsonConverterFactory).Assembly,
                                                                      typeof(JsonToken).Assembly,
                                                                      typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                      typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      outputs.Keys.Should().Contain(k => k.Contains("Thinktecture.Tests.NativePet.Custom.ObjectFactories.g.cs"));
      AssertContainingUnion(outputs.Values, "NativePet");
   }

   [Fact]
   public void Should_render_generic_partial_union_when_value_object_is_nested_in_generic_union_declaration()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public sealed record Error(string Message);

            public partial union Outcome<T>(T, Error)
               where T : class
            {
               [ValueObject<int>]
               public partial struct Code;
            }
         }
         """ + CSharp15Polyfills.Source;

      var outputs = GetGeneratedOutputs<ValueObjectSourceGenerator>(source, typeof(ComplexValueObjectAttribute).Assembly);

      outputs.Should().NotBeEmpty();
      outputs.Values.Should().AllSatisfy(o => o.Should().Contain("partial union Outcome<T>\n{").And.NotContain("partial struct Outcome"));
   }

   [Fact]
   public void Should_render_each_containing_type_with_its_own_keyword_when_nesting_is_deeper_than_one_level()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public partial union Deep1(int, string)
            {
               public partial class Inner
               {
                  [ValueObject<int>]
                  public partial struct Value1;
               }
            }

            public partial class Outer
            {
               public partial union Deep2(int, string)
               {
                  public partial record struct Middle
                  {
                     [ValueObject<int>]
                     public partial struct Value2;
                  }
               }
            }
         }
         """ + CSharp15Polyfills.Source;

      var outputs = GetGeneratedOutputs<ValueObjectSourceGenerator>(source, typeof(ComplexValueObjectAttribute).Assembly);

      var value1 = outputs.Single(o => o.Key.Contains("Thinktecture.Tests.Deep1.Inner.Value1.ValueObject.g.cs")).Value;
      value1.Should().Contain("partial union Deep1\n{\npartial class Inner\n{");

      var value2 = outputs.Single(o => o.Key.Contains("Thinktecture.Tests.Outer.Deep2.Middle.Value2.ValueObject.g.cs")).Value;
      value2.Should().Contain("partial class Outer\n{\npartial union Deep2\n{\npartial record struct Middle\n{");
   }

   [Fact]
   public void Should_render_partial_union_without_modifiers_when_union_declaration_is_readonly_and_has_two_parts()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public readonly partial union Number(int, long);

            public readonly partial union Number
            {
               [ValueObject<int>]
               public partial struct Digits;
            }
         }
         """ + CSharp15Polyfills.Source;

      var outputs = GetGeneratedOutputs<ValueObjectSourceGenerator>(source, typeof(ComplexValueObjectAttribute).Assembly);

      outputs.Should().NotBeEmpty();
      outputs.Values.Should().AllSatisfy(o => o.Should().Contain("\npartial union Number\n{"));
   }

   [Fact]
   public void Should_keep_partial_struct_when_containing_struct_has_the_union_attribute_of_dotnet()
   {
      var source = """
         #nullable enable
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [System.Runtime.CompilerServices.Union]
            public partial struct ManualUnion : System.Runtime.CompilerServices.IUnion
            {
               public ManualUnion(int value) { Value = value; }
               public ManualUnion(string value) { Value = value; }
               public object? Value { get; }

               [ValueObject<int>]
               public partial struct Age;
            }
         }
         """ + CSharp15Polyfills.Source;

      var outputs = GetGeneratedOutputs<ValueObjectSourceGenerator>(source, typeof(ComplexValueObjectAttribute).Assembly);

      outputs.Should().NotBeEmpty();
      outputs.Values.Should().AllSatisfy(o => o.Should().Contain("\npartial struct ManualUnion\n{").And.NotContain("partial union"));
   }

   [Fact]
   public void Should_regenerate_auxiliary_files_when_containing_struct_becomes_union_declaration()
   {
      // Guards the equality of 'ContainingTypeState': without 'IsUnionDeclaration' in 'Equals' the driver keeps the old output.
      var initialSource = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public partial struct Container
            {
               [ValueObject<int>]
               public partial struct TestValueObject
               {
               }
            }
         }
         """ + CSharp15Polyfills.Source;

      var editedSource = initialSource.Replace("public partial struct Container", "public partial union Container(int, string)");

      var outputs = GetGeneratedOutputsAfterEdit<ValueObjectSourceGenerator>(
         initialSource,
         editedSource,
         ".Formattable",
         typeof(ValueObjectAttribute<int>).Assembly);

      var formattable = outputs.Values.Single();

      formattable.Should().Contain("partial union Container");
      formattable.Should().NotContain("partial struct Container");
   }

   private static void AssertContainingUnion(System.Collections.Generic.IEnumerable<string> outputs, string unionName)
   {
      outputs.Should().AllSatisfy(o => o.Should().Contain($"\npartial union {unionName}\n{{").And.NotContain($"partial struct {unionName}"));
   }
}
