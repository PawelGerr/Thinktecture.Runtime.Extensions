using System.Threading.Tasks;
using MessagePack;
using Thinktecture.CodeAnalysis.SmartEnums;
using Thinktecture.Formatters;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

public class MessagePackSmartEnumSourceGeneratorTests : SourceGeneratorTestsBase
{
   public MessagePackSmartEnumSourceGeneratorTests(ITestOutputHelper output)
      : base(output, 1_000)
   {
   }

   [Fact]
   public async Task Should_generate_MessagePackFormatter_and_Attribute_if_Attribute_is_missing()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [SmartEnum<string>]
         	public partial class TestEnum
         	{
               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_MessagePackFormatter_for_enum_without_namespace()
   {
      var source = """

         using System;
         using Thinktecture;

         [SmartEnum<string>]
         public partial class TestEnum
         {
            public static readonly TestEnum Item1 = default!;
            public static readonly TestEnum Item2 = default!;
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public void Should_not_generate_MessagePackFormatter_and_attribute_if_Attribute_is_present()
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

            [SmartEnum<string>]
            [MessagePackFormatter(typeof(TestEnumMessagePackFormatter))]
         	public partial class TestEnum
         	{
               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public void Should_not_generate_MessagePackFormatter_for_keyless_enum()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [SmartEnum]
         	public partial class TestEnum
         	{
               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public void Should_not_generate_Formatter_when_disabled_via_SerializationFrameworks()
   {
      var source = """

         using System;
         using Thinktecture;

         [SmartEnum<string>(SerializationFrameworks = SerializationFrameworks.SystemTextJson)]
         public partial class TestEnum
         {
            public static readonly TestEnum Item1 = default!;
            public static readonly TestEnum Item2 = default!;
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public async Task Should_generate_Formatter_when_enabled_via_SerializationFrameworks()
   {
      var source = """

         using System;
         using Thinktecture;

         [SmartEnum<string>(SerializationFrameworks = SerializationFrameworks.MessagePack)]
         public partial class TestEnum
         {
            public static readonly TestEnum Item1 = default!;
            public static readonly TestEnum Item2 = default!;
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   // Key Type Variations Tests

   [Fact]
   public async Task Should_generate_formatter_for_int_key()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [SmartEnum<int>]
            public partial class StatusCode
            {
               public static readonly StatusCode Ok = default!;
               public static readonly StatusCode NotFound = default!;
               public static readonly StatusCode ServerError = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_formatter_for_guid_key()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [SmartEnum<Guid>]
            public partial class EntityId
            {
               public static readonly EntityId First = default!;
               public static readonly EntityId Second = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_formatter_for_enum_as_key()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public enum UnderlyingEnum
            {
               Value1 = 1,
               Value2 = 2
            }

            [SmartEnum<UnderlyingEnum>]
            public partial class SmartEnumWithEnumKey
            {
               public static readonly SmartEnumWithEnumKey First = default!;
               public static readonly SmartEnumWithEnumKey Second = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   // Structural Variations Tests

   [Fact]
   public async Task Should_generate_formatter_for_nested_enum()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public partial class OuterClass
            {
               [SmartEnum<string>]
               public partial class NestedEnum
               {
                  public static readonly NestedEnum Item1 = default!;
                  public static readonly NestedEnum Item2 = default!;
               }
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_formatter_for_deeply_nested_enum()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public partial class Level1
            {
               public partial class Level2
               {
                  [SmartEnum<int>]
                  public partial class DeeplyNestedEnum
                  {
                     public static readonly DeeplyNestedEnum Item1 = default!;
                     public static readonly DeeplyNestedEnum Item2 = default!;
                  }
               }
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_formatter_for_enum_with_derived_types()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [SmartEnum<int>]
            public abstract partial class BaseEnum
            {
               public static readonly BaseEnum Item1 = new DerivedEnum1(1);
               public static readonly BaseEnum Item2 = new DerivedEnum2(2);

               private sealed class DerivedEnum1 : BaseEnum
               {
                  public DerivedEnum1(int key) : base(key)
                  {
                  }
               }

               private sealed class DerivedEnum2 : BaseEnum
               {
                  public DerivedEnum2(int key) : base(key)
                  {
                  }
               }
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   // Configuration Variations Tests

   [Fact]
   public async Task Should_generate_formatter_for_enum_with_field_key_member()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [SmartEnum<string>(KeyMemberKind = MemberKind.Field, KeyMemberAccessModifier = AccessModifier.Public, KeyMemberName = "Key")]
            public partial class TestEnum
            {
               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_formatter_for_enum_with_custom_key_member_name()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [SmartEnum<int>(KeyMemberName = "Identifier")]
            public partial class TestEnum
            {
               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_formatter_for_enum_with_private_key_member()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [SmartEnum<string>(KeyMemberAccessModifier = AccessModifier.Private)]
            public partial class TestEnum
            {
               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_formatter_with_multiple_serialization_frameworks()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [SmartEnum<string>(SerializationFrameworks = SerializationFrameworks.MessagePack | SerializationFrameworks.SystemTextJson)]
            public partial class TestEnum
            {
               public static readonly TestEnum Item1 = default!;
               public static readonly TestEnum Item2 = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_formatter_for_multiple_enums_in_same_file()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [SmartEnum<string>]
            public partial class FirstEnum
            {
               public static readonly FirstEnum Item1 = default!;
               public static readonly FirstEnum Item2 = default!;
            }

            [SmartEnum<int>]
            public partial class SecondEnum
            {
               public static readonly SecondEnum Item1 = default!;
               public static readonly SecondEnum Item2 = default!;
            }
         }

         """;
      var outputs = GetGeneratedOutputs<SmartEnumSourceGenerator>(source,
                                                                  ".MessagePack",
                                                                  typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.FirstEnum.MessagePack.g.cs",
                        "Thinktecture.Tests.SecondEnum.MessagePack.g.cs");
   }

   [Fact]
   public async Task Should_generate_formatter_for_enum_with_single_item()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [SmartEnum<string>]
            public partial class SingleItemEnum
            {
               public static readonly SingleItemEnum OnlyItem = default!;
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_formatter_for_keyed_enum_nested_in_generic_class()
   {
      var source = """

         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public partial class Outer<T>
            {
               [SmartEnum<int>]
               public partial class TestEnum
               {
                  public static readonly TestEnum Item1 = default!;
               }
            }
         }

         """;
      var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source,
                                                                ".MessagePack",
                                                                typeof(ISmartEnum<>).Assembly, typeof(ThinktectureMessagePackFormatter<,,>).Assembly, typeof(MessagePackFormatterAttribute).Assembly, typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly);

      await VerifyAsync(output);
   }
}
