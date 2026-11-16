using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Thinktecture.Runtime.Tests.CompilerUnions;

[AdHocUnion<string, int>(T1IsNullableReferenceType = true)]
[System.Runtime.CompilerServices.Union]
[ObjectFactory<string>(UseForSerialization = SerializationFrameworks.SystemTextJson)]
public partial struct NullableTextOrNumberWithObjectFactory
{
   public string ToValue()
   {
      return Switch(@string: text => Object.ReferenceEquals(text, null) ? "null" : "S:" + text,
                    int32: number => "N:" + number.ToString(CultureInfo.InvariantCulture));
   }

   public static ValidationError? Validate(string? value, IFormatProvider? provider, out NullableTextOrNumberWithObjectFactory item)
   {
      item = new NullableTextOrNumberWithObjectFactory(0);
      return null;
   }
}

[ComplexValueObject]
public partial class OwnerOfNullableStructUnion
{
   public NullableTextOrNumberWithObjectFactory? Member { get; }
   public int Other { get; }
}

public class NullableStructUnionMemberTests
{
   private static readonly JsonSerializerOptions _options = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

   [Fact]
   public void Should_write_nullable_struct_union_member_when_its_content_is_null()
   {
      var withNullContent = OwnerOfNullableStructUnion.Create(new NullableTextOrNumberWithObjectFactory((string?)null), 1);

      JsonSerializer.Serialize(withNullContent, _options).Should().Be("{\"Member\":\"null\",\"Other\":1}");
   }

   [Fact]
   public void Should_skip_nullable_struct_union_member_when_it_has_no_value()
   {
      var withoutValue = OwnerOfNullableStructUnion.Create(null, 1);

      JsonSerializer.Serialize(withoutValue, _options).Should().Be("{\"Other\":1}");
   }
}
