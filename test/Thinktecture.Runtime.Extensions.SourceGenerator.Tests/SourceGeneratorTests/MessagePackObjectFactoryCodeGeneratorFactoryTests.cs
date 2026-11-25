using System.Threading.Tasks;
using MessagePack;
using Thinktecture.CodeAnalysis;
using Thinktecture.CodeAnalysis.ObjectFactories;
using Thinktecture.Formatters;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

public class MessagePackObjectFactoryCodeGeneratorFactoryTests : SourceGeneratorTestsBase
{
   public MessagePackObjectFactoryCodeGeneratorFactoryTests(ITestOutputHelper output)
      : base(output, 2_000)
   {
   }

   [Fact]
   public void Instance_should_not_be_null()
   {
      MessagePackObjectFactoryCodeGeneratorFactory.Instance.Should().NotBeNull();
   }

   [Fact]
   public void Instance_should_return_same_instance()
   {
      var instance1 = MessagePackObjectFactoryCodeGeneratorFactory.Instance;
      var instance2 = MessagePackObjectFactoryCodeGeneratorFactory.Instance;

      instance1.Should().BeSameAs(instance2);
   }

   [Fact]
   public void CodeGeneratorName_should_return_correct_value()
   {
      var instance = MessagePackObjectFactoryCodeGeneratorFactory.Instance;

      instance.CodeGeneratorName.Should().Be("MessagePack-ObjectFactory-CodeGenerator");
   }

   [Fact]
   public void Instance_should_be_IKeyedSerializerCodeGeneratorFactory()
   {
      MessagePackObjectFactoryCodeGeneratorFactory.Instance.Should().BeAssignableTo<IKeyedSerializerCodeGeneratorFactory>();
   }

   [Fact]
   public async Task Should_generate_MessagePack_formatter_for_smart_enum_with_ObjectFactory()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [SmartEnum<int>]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.MessagePack)]
         	public partial class TestEnum
         	{
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestEnum? item)
               {
                  item = default;
                  return null;
               }

               public string ToValue() => default!;

               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ISmartEnum<>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePack_formatter_for_value_object_with_ObjectFactory()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [ValueObject<int>]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.MessagePack)]
         	public partial class TestValueObject
            {
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestValueObject? item)
               {
                  item = default;
                  return null;
               }

               public string ToValue() => default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ValueObjectAttribute<>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePack_formatter_for_ObjectFactory_with_SerializationFrameworks_All()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [SmartEnum<int>]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.All)]
         	public partial class TestEnum
         	{
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestEnum? item)
               {
                  item = default;
                  return null;
               }

               public string ToValue() => default!;

               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ISmartEnum<>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public void Should_not_generate_MessagePack_formatter_for_ObjectFactory_with_SerializationFrameworks_None()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [SmartEnum<int>]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.None)]
         	public partial class TestEnum
         	{
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestEnum? item)
               {
                  item = default;
                  return null;
               }

               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ISmartEnum<>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public void Should_not_generate_MessagePack_formatter_for_ObjectFactory_with_SerializationFrameworks_SystemTextJson_only()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [SmartEnum<int>]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.SystemTextJson)]
         	public partial class TestEnum
         	{
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestEnum? item)
               {
                  item = default;
                  return null;
               }

               public string ToValue() => default!;

               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ISmartEnum<>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public void Should_not_generate_when_MessagePackFormatterAttribute_is_present()
   {
      var source = """

         using System;
         using MessagePack;
         using MessagePack.Formatters;

         namespace Thinktecture.Tests
         {
            public class TestEnumMessagePackFormatter : IMessagePackFormatter<TestEnum>
            {
               public void Serialize(ref MessagePackWriter writer, TestEnum value, MessagePackSerializerOptions options)
               {
                  throw new NotImplementedException();
               }

               public TestEnum Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
               {
                  throw new NotImplementedException();
               }
            }

            [SmartEnum<int>]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.MessagePack)]
            [MessagePackFormatter(typeof(TestEnumMessagePackFormatter))]
         	public partial class TestEnum
         	{
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestEnum? item)
               {
                  item = default;
                  return null;
               }

               public string ToValue() => default!;

               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ISmartEnum<>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public async Task Should_generate_MessagePack_formatter_for_multiple_ObjectFactories_with_MessagePack_enabled()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [SmartEnum<int>]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.MessagePack)]
            [ObjectFactory<Guid>(UseForSerialization = SerializationFrameworks.SystemTextJson)]
         	public partial class TestEnum : IConvertible<Guid>, IConvertible<string>
         	{
               public static ValidationError? Validate(Guid value, IFormatProvider? provider, out TestEnum? item)
               {
                  item = default;
                  return null;
               }

               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestEnum? item)
               {
                  item = default;
                  return null;
               }

               Guid IConvertible<Guid>.ToValue() => default!;

               string IConvertible<string>.ToValue() => default!;

               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ISmartEnum<>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public void Should_not_generate_when_all_ObjectFactories_exclude_MessagePack()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [SmartEnum<int>]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.SystemTextJson)]
            [ObjectFactory<Guid>(UseForSerialization = SerializationFrameworks.NewtonsoftJson)]
         	public partial class TestEnum : IConvertible<Guid>, IConvertible<string>
         	{
               public static ValidationError? Validate(Guid value, IFormatProvider? provider, out TestEnum? item)
               {
                  item = default;
                  return null;
               }

               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestEnum? item)
               {
                  item = default;
                  return null;
               }

               Guid IConvertible<Guid>.ToValue() => default!;

               string IConvertible<string>.ToValue() => default!;

               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ISmartEnum<>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public async Task Should_generate_MessagePack_formatter_for_struct_with_ObjectFactory()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [ValueObject<int>]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.MessagePack)]
         	public partial struct TestValueObject
            {
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestValueObject item)
               {
                  item = default;
                  return null;
               }

               public string ToValue() => default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ValueObjectAttribute<>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePack_formatter_for_complex_value_object_with_ObjectFactory()
   {
      var source = """

         using System;
         using Thinktecture;

         #nullable enable

         namespace Thinktecture.Tests
         {
            [ComplexValueObject]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.MessagePack)]
         	public partial class TestValueObject
         	{
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestValueObject? item)
               {
                  item = default;
                  return null;
               }

               public string ToValue() => default!;

               [MemberEqualityComparer<ComparerAccessors.StringOrdinal, string>]
               public readonly string _stringValue;

               public int IntValue { get; }
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ComplexValueObjectAttribute).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePack_formatter_for_union_with_ObjectFactory()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [AdHocUnion<string, int>]
            [ObjectFactory<double>(UseForSerialization = SerializationFrameworks.MessagePack)]
            public partial class TestUnion
            {
               public static ValidationError? Validate(double value, IFormatProvider? provider, out TestUnion? item)
               {
                  item = default;
                  return null;
               }

               public double ToValue() => default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(AdHocUnionAttribute<,>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   // A ReadOnlySpan<char> object factory has no MessagePack converter path. Even when it is flagged
   // for MessagePack serialization, the generator must fall back to the key member instead of emitting
   // ReadOnlySpan<char> as the formatter's key type argument, which cannot compile.
   [Fact]
   public async Task Should_fall_back_to_key_member_when_span_ObjectFactory_is_flagged_for_MessagePack()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [ValueObject<string>]
            [KeyMemberEqualityComparer<ComparerAccessors.StringOrdinal, string>]
            [ObjectFactory<ReadOnlySpan<char>>(UseForSerialization = SerializationFrameworks.All)]
         	public partial class TestValueObject
            {
               public static ValidationError? Validate(ReadOnlySpan<char> value, IFormatProvider? provider, out TestValueObject? item)
               {
                  item = default;
                  return null;
               }

               public ReadOnlySpan<char> ToValue() => default!;
            }
         }

         """;
      var output = GetGeneratedOutput<Thinktecture.CodeAnalysis.ValueObjects.ValueObjectSourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ValueObjectAttribute<>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   // The exclusion covers every ref struct, not only ReadOnlySpan<char>: no ref struct can be a generic argument
   // of the generated formatter. A ReadOnlySpan<byte> factory flagged for MessagePack must therefore fall back to
   // the key member as well.
   [Fact]
   public async Task Should_fall_back_to_key_member_when_byte_span_ObjectFactory_is_flagged_for_MessagePack()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [ValueObject<string>]
            [KeyMemberEqualityComparer<ComparerAccessors.StringOrdinal, string>]
            [ObjectFactory<ReadOnlySpan<byte>>(UseForSerialization = SerializationFrameworks.All)]
         	public partial class TestValueObject
            {
               public static ValidationError? Validate(ReadOnlySpan<byte> value, IFormatProvider? provider, out TestValueObject? item)
               {
                  item = default;
                  return null;
               }

               public ReadOnlySpan<byte> ToValue() => default!;
            }
         }

         """;
      var output = GetGeneratedOutput<Thinktecture.CodeAnalysis.ValueObjects.ValueObjectSourceGenerator>(source,
                                                                    ".MessagePack",
                                                                    typeof(ValueObjectAttribute<>).Assembly,
                                                                    typeof(ObjectFactoryAttribute).Assembly,
                                                                    typeof(ThinktectureMessagePackFormatter<,,>).Assembly,
                                                                    typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      output.Should().NotContain("ReadOnlySpan<byte>");

      await VerifyAsync(output);
   }
}
