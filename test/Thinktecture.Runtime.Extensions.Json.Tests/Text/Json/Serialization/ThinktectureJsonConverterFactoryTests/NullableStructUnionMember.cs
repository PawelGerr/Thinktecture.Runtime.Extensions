using System.Text.Json;
using System.Text.Json.Serialization;
using Thinktecture.Runtime.Tests.TestAdHocUnions;
using Thinktecture.Runtime.Tests.TestValueObjects;

namespace Thinktecture.Runtime.Tests.Text.Json.Serialization.ThinktectureJsonConverterFactoryTests;

// The member is a Nullable<T> of a struct union. Whether the member is written depends on HasValue
// of the Nullable<T> and not on the content of the union.
public class NullableStructUnionMember
{
   private static readonly JsonSerializerOptions _options = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

   [Fact]
   public void Should_write_nullable_struct_union_member_when_its_content_is_null()
   {
      var withNullContent = ComplexValueObjectWithNullableStructUnionMember.Create(new TestUnion_struct_nullablestring_int_with_ObjectFactory((string)null), 1);

      var json = JsonSerializer.Serialize(withNullContent, _options);

      json.Should().Be("{\"Member\":\"null\",\"Other\":1}");
   }

   [Fact]
   public void Should_skip_nullable_struct_union_member_when_it_has_no_value()
   {
      var withoutValue = ComplexValueObjectWithNullableStructUnionMember.Create(null, 1);

      var json = JsonSerializer.Serialize(withoutValue, _options);

      json.Should().Be("{\"Other\":1}");
   }
}
