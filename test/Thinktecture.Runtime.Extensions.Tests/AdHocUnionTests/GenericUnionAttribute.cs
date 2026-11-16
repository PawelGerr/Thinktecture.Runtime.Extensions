using Thinktecture.Runtime.Tests.TestAdHocUnions;

namespace Thinktecture.Runtime.Tests.AdHocUnionTests;

public class GenericUnionAttribute
{
   [Fact]
   public void Should_generate_Switch_and_Map_when_type_has_generic_UnionAttribute()
   {
      var text = new TestUnionWithGenericUnionAttribute("value");
      var number = new TestUnionWithGenericUnionAttribute(42);

      text.Map(text: 1, int32: 2).Should().Be(1);
      number.Map(text: 1, int32: 2).Should().Be(2);

      text.Switch(text: s => s, int32: i => i.ToString()).Should().Be("value");
      number.Switch(text: s => s, int32: i => i.ToString()).Should().Be("42");
   }

   [Fact]
   public void Should_generate_conversion_operators_and_equality_when_type_has_generic_UnionAttribute()
   {
      TestUnionWithGenericUnionAttribute union = "value";

      union.IsText.Should().BeTrue();
      union.AsText.Should().Be("value");
      union.Value.Should().Be("value");
      ((string)union).Should().Be("value");
      union.Should().Be(new TestUnionWithGenericUnionAttribute("value"));
      (union == new TestUnionWithGenericUnionAttribute(42)).Should().BeFalse();
   }

   [Fact]
   public void Should_apply_attribute_settings_when_type_has_generic_UnionAttribute()
   {
      typeof(TestUnionWithGenericUnionAttribute).GetMethods().Should().Contain(m => m.Name == "SwitchPartially");
      typeof(TestUnionWithGenericUnionAttribute).GetMethods().Should().NotContain(m => m.Name == "MapPartially");
      typeof(TestUnionWithGenericUnionAttribute).GetProperty("IsText").Should().NotBeNull();
      typeof(TestUnionWithGenericUnionAttribute).GetProperty("IsString").Should().BeNull();
   }
}
