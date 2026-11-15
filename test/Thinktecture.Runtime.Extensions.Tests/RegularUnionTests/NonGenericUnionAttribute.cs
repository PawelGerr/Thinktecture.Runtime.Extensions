using Thinktecture.Runtime.Tests.TestRegularUnions;

namespace Thinktecture.Runtime.Tests.RegularUnionTests;

public class NonGenericUnionAttribute
{
   [Fact]
   public void Should_generate_Switch_and_Map_when_type_has_UnionAttribute()
   {
      TestUnionWithUnionAttribute first = new TestUnionWithUnionAttribute.First();
      TestUnionWithUnionAttribute second = new TestUnionWithUnionAttribute.Second("value");

      first.Map(first: 1, second: 2).Should().Be(1);
      second.Map(first: 1, second: 2).Should().Be(2);

      first.Switch(first: _ => "first", second: s => s.Value).Should().Be("first");
      second.Switch(first: _ => "first", second: s => s.Value).Should().Be("value");
   }

   [Fact]
   public void Should_generate_conversion_operator_when_type_has_UnionAttribute()
   {
      TestUnionWithUnionAttribute union = "value";

      union.Should().BeOfType<TestUnionWithUnionAttribute.Second>().Which.Value.Should().Be("value");
   }

   [Fact]
   public void Should_apply_attribute_settings_when_type_has_UnionAttribute()
   {
      typeof(TestUnionWithUnionAttribute).GetMethods().Should().Contain(m => m.Name == "SwitchPartially");
      typeof(TestUnionWithUnionAttribute).GetMethods().Should().NotContain(m => m.Name == "MapPartially");
   }
}
