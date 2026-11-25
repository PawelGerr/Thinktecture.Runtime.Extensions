using System.Threading.Tasks;
using MessagePack;
using Thinktecture.CodeAnalysis.ValueObjects;
using Thinktecture.Formatters;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

public class MessagePackValueObjectSourceGeneratorTests : SourceGeneratorTestsBase
{
   public MessagePackValueObjectSourceGeneratorTests(ITestOutputHelper output)
      : base(output, 6_000)
   {
   }

   [Fact]
   public async Task Should_generate_MessagePackFormatter_and_attribute_for_keyed_class()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
           [ValueObject<string>]
         	public partial class TestValueObject
         	{
           }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePackFormatter_and_attribute_for_keyed_class_without_namespace()
   {
      var source = """

         using System;
         using Thinktecture;

         [ValueObject<string>]
         public partial class TestValueObject
         {
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePackFormatter_and_attribute_for_keyed_struct()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
           [ValueObject<string>]
         	public partial struct TestValueObject
         	{
           }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePackFormatter_and_attribute_for_complex_class()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
           [ComplexValueObject]
         	public partial class TestValueObject
         	{
               public readonly string ReferenceField;
               public int StructProperty { get; }
               public decimal? NullableStructProperty { get; }
           }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePackFormatter_and_attribute_for_complex_class_without_namespace()
   {
      var source = """

         using System;
         using Thinktecture;

         [ComplexValueObject]
         public partial class TestValueObject
         {
            public readonly string ReferenceField;
            public int StructProperty { get; }
            public decimal? NullableStructProperty { get; }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePackFormatter_and_attribute_for_complex_struct()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
           [ComplexValueObject]
         	public partial struct TestValueObject
         	{
               public readonly string ReferenceField;
               public int StructProperty { get; }
               public decimal? NullableStructProperty { get; }
           }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePackFormatter_for_complex_value_object_with_partial_keys()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [ComplexValueObject(DefaultStringComparison = StringComparison.OrdinalIgnoreCase)]
            public partial class ComplexValueObjectWithPartialKeys
            {
               public decimal Property1 { get; }

               [MessagePack.Key(5)]
               public string Property2 { get; }

               public int Property3 { get; }
            }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public void Should_not_generate_Formatter_for_keyed_when_disabled_via_SerializationFrameworks()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [ValueObject<string>(SerializationFrameworks = SerializationFrameworks.SystemTextJson)]
         	public partial class TestValueObject
         	{
            }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public async Task Should_generate_Formatter_for_keyed_when_enabled_via_SerializationFrameworks()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [ValueObject<string>(SerializationFrameworks = SerializationFrameworks.MessagePack)]
         	public partial class TestValueObject
         	{
            }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public void Should_not_generate_Formatter_for_complex_when_disabled_via_SerializationFrameworks()
   {
      var source = """

         using System;
         using Thinktecture;

         #nullable disable

         namespace Thinktecture.Tests;

         [ComplexValueObject(SerializationFrameworks = SerializationFrameworks.SystemTextJson)]
         public partial class ComplexValueObjectWithNonNullProperty
         {
            public int Property { get; }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public async Task Should_generate_Formatter_for_complex_when_enabled_via_SerializationFrameworks()
   {
      var source = """

         using System;
         using Thinktecture;

         #nullable disable

         namespace Thinktecture.Tests;

         [ComplexValueObject(SerializationFrameworks = SerializationFrameworks.MessagePack)]
         public partial class ComplexValueObjectWithNonNullProperty
         {
            public int Property { get; }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_JsonConverter_for_complex_with_properties_disallowing_default_values()
   {
      var source = """

         using System;
         using Thinktecture;

         #nullable disable

         namespace Thinktecture.Tests;

         public class ClassDisallowingDefaultValues : IDisallowDefaultValue;
         public struct StructDisallowingDefaultValues : IDisallowDefaultValue;

         [ComplexValueObject]
         public partial class TestValueObject
         {
            public readonly ClassDisallowingDefaultValues _nonNullableReferenceType;
            public readonly ClassDisallowingDefaultValues? _nullableReferenceType;
            public readonly StructDisallowingDefaultValues _nonNullableStruct;
            public readonly StructDisallowingDefaultValues? _nullableStruct;
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_JsonConverter_for_generic_complex_value_object()
   {
      var source = """

         using System;
         using Thinktecture;

         #nullable disable

         namespace Thinktecture.Tests;

         [ComplexValueObject]
          public partial class ComplexValueObject<T1, T2, T3>
             where T1 : class, IEquatable<T1>
             where T3 : struct
          {
             public T1 Property { get; }
             public T2? NullableProperty { get; }
             public T3 StructProperty { get; }
             public T3? NullableStructProperty { get; }
          }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePackFormatter_for_keyed_value_object_nested_in_generic_class()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public partial class Outer<T>
            {
               [ValueObject<int>]
               public partial class TestValueObject;
            }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePackFormatter_for_complex_value_object_nested_in_generic_class()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public partial class Outer<T>
            {
               [ComplexValueObject]
               public partial class TestValueObject
               {
                  public int Value { get; }
               }
            }
         }

         """;
      var output = GetGeneratedOutput<ValueObjectSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ComplexValueObjectAttribute).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }
}
