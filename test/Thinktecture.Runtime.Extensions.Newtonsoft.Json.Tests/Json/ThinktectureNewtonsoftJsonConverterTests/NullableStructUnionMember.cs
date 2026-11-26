using Newtonsoft.Json;
using Thinktecture.Runtime.Tests.TestAdHocUnions;
using Thinktecture.Runtime.Tests.TestValueObjects;

namespace Thinktecture.Runtime.Tests.Json.ThinktectureNewtonsoftJsonConverterTests;

// The member is a Nullable<T> of a struct union. Whether the member is written depends on HasValue
// of the Nullable<T> and not on the content of the union.
public class NullableStructUnionMember
{
   private static readonly JsonSerializerSettings _settings = new() { NullValueHandling = NullValueHandling.Ignore };

   [Fact]
   public void Should_write_nullable_struct_union_member_when_its_content_is_null()
   {
      var withNullContent = ComplexValueObjectWithNullableStructUnionMember.Create(new TestUnion_struct_nullablestring_int_with_ObjectFactory((string)null), 1);

      var json = JsonConvert.SerializeObject(withNullContent, _settings);

      json.Should().Be("{\"Member\":\"null\",\"Other\":1}");
   }

   [Fact]
   public void Should_skip_nullable_struct_union_member_when_it_has_no_value()
   {
      var withoutValue = ComplexValueObjectWithNullableStructUnionMember.Create(null, 1);

      var json = JsonConvert.SerializeObject(withoutValue, _settings);

      json.Should().Be("{\"Other\":1}");
   }
}
