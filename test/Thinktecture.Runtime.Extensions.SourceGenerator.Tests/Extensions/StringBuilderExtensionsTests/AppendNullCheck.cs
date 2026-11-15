using System.Text;

namespace Thinktecture.Runtime.Tests.StringBuilderExtensionsTests;

public class AppendNullCheck
{
   [Theory]
   [InlineData(true, false, false, "global::System.Object.ReferenceEquals(value, null)")]
   [InlineData(true, false, true, "!global::System.Object.ReferenceEquals(value, null)")]
   [InlineData(false, false, false, "value is null")]
   [InlineData(false, false, true, "value is not null")]
   [InlineData(false, true, false, "!value.HasValue")]
   [InlineData(false, true, true, "value.HasValue")]
   [InlineData(true, true, false, "global::System.Object.ReferenceEquals(value, null)")]
   public void Should_render_reference_equality_HasValue_or_pattern_when_operand_kind_and_negation_vary(bool isReferenceType, bool isNullableStruct, bool negate, string expected)
   {
      new StringBuilder().AppendNullCheckPrefix(isReferenceType, isNullableStruct, negate).Append("value").AppendNullCheckSuffix(isReferenceType, isNullableStruct, negate).ToString().Should().Be(expected);
   }
}
