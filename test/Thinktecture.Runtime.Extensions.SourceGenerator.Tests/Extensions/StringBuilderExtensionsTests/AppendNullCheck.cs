using System.Text;

namespace Thinktecture.Runtime.Tests.StringBuilderExtensionsTests;

public class AppendNullCheck
{
   [Theory]
   [InlineData(true, false, "global::System.Object.ReferenceEquals(value, null)")]
   [InlineData(true, true, "!global::System.Object.ReferenceEquals(value, null)")]
   [InlineData(false, false, "value is null")]
   [InlineData(false, true, "value is not null")]
   public void Should_render_reference_equality_or_pattern_when_operand_kind_and_negation_vary(bool isReferenceType, bool negate, string expected)
   {
      new StringBuilder().AppendNullCheckPrefix(isReferenceType, negate).Append("value").AppendNullCheckSuffix(isReferenceType, negate).ToString().Should().Be(expected);
   }
}
