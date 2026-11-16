using System.Threading.Tasks;
using Thinktecture.CodeAnalysis.ObjectFactories;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

public class JsonAdHocUnionSourceGeneratorTests : SourceGeneratorTestsBase
{
   public JsonAdHocUnionSourceGeneratorTests(ITestOutputHelper output)
      : base(output, 1_000)
   {
   }

   [Fact]
   public async Task Should_generate_attribute_if_attribute_is_missing()
   {
      var source = """

         using System;

         namespace Thinktecture.Tests
         {
            [AdHocUnion<string, int>]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.All)]
            public partial class TestUnion
            {
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestUnion? item)
               {
                  item = default;
                  return null;
               }

               public string ToValue() => default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".Json",
                                                                    typeof(RegularUnionAttribute).Assembly, typeof(Thinktecture.Text.Json.Serialization.ThinktectureJsonConverter<,,>).Assembly, typeof(System.Text.Json.JsonDocument).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public async Task Should_generate_attribute_for_type_without_namespace()
   {
      var source = """

         using System;
         using Thinktecture;

         [AdHocUnion<string, int>]
         [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.All)]
         public partial class TestUnion
         {
            public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestUnion? item)
            {
               item = default;
               return null;
            }

            public string ToValue() => default!;
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".Json",
                                                                    typeof(RegularUnionAttribute).Assembly, typeof(Thinktecture.Text.Json.Serialization.ThinktectureJsonConverter<,,>).Assembly, typeof(System.Text.Json.JsonDocument).Assembly);

      await VerifyAsync(output);
   }

   [Fact]
   public void Should_not_generate_attribute_if_no_factory()
   {
      var source = """

         using System;
         using System.Text.Json.Serialization;

         namespace Thinktecture.Tests
         {
            public class TestJsonConverter
            {
            }

            [AdHocUnion<string, int>]
            public partial class TestUnion;
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".Json",
                                                                    typeof(RegularUnionAttribute).Assembly, typeof(Thinktecture.Text.Json.Serialization.ThinktectureJsonConverter<,,>).Assembly, typeof(System.Text.Json.JsonDocument).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public void Should_not_generate_attribute_if_attribute_is_present()
   {
      var source = """

         using System;
         using System.Text.Json.Serialization;

         namespace Thinktecture.Tests
         {
            public class TestJsonConverter
            {
            }

            [AdHocUnion<string, int>]
            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.All)]
            [JsonConverter(typeof(TestJsonConverter))]
            public partial class TestUnion
            {
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestUnion? item)
               {
                  item = default;
                  return null;
               }

               public string ToValue() => default!;
            }
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".Json",
                                                                    typeof(RegularUnionAttribute).Assembly, typeof(Thinktecture.Text.Json.Serialization.ThinktectureJsonConverter<,,>).Assembly, typeof(System.Text.Json.JsonDocument).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public void Should_not_generate_attribute_when_disabled_via_SerializationFrameworks()
   {
      var source = """

         using System;
         using Thinktecture;

         [AdHocUnion<string, int>]
         [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.MessagePack)]
         public partial class TestUnion
         {
            public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestUnion? item)
            {
               item = default;
               return null;
            }

            public string ToValue() => default!;
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".Json",
                                                                    typeof(RegularUnionAttribute).Assembly, typeof(Thinktecture.Text.Json.Serialization.ThinktectureJsonConverter<,,>).Assembly, typeof(System.Text.Json.JsonDocument).Assembly);

      output.Should().BeNull();
   }

   [Fact]
   public async Task Should_generate_attribute_when_enabled_via_SerializationFrameworks()
   {
      var source = """

         using System;
         using Thinktecture;

         [AdHocUnion<string, int>]
         [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.SystemTextJson)]
         public partial class TestUnion
         {
            public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestUnion? item)
            {
               item = default;
               return null;
            }

            public string ToValue() => default!;
         }

         """;
      var output = GetGeneratedOutput<ObjectFactorySourceGenerator>(source,
                                                                    ".Json",
                                                                    typeof(RegularUnionAttribute).Assembly, typeof(Thinktecture.Text.Json.Serialization.ThinktectureJsonConverter<,,>).Assembly, typeof(System.Text.Json.JsonDocument).Assembly);

      await VerifyAsync(output);
   }
}
