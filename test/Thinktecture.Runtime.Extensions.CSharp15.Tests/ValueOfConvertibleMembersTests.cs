namespace Thinktecture.Runtime.Tests.CompilerUnions;

// 'int' converts implicitly to 'double'. The 'Value' of the union must still return the content with its own type,
// because the compiler tests 'Value' in a pattern on a union type.
[Union<int, double>]
[System.Runtime.CompilerServices.Union]
public partial struct NumberOrFraction;

[Union<int, double>]
[System.Runtime.CompilerServices.Union]
public partial class NumberOrFractionClass;

public class ValueOfConvertibleMembersTests
{
   [Fact]
   public void Should_return_value_of_the_member_type_when_one_member_type_converts_implicitly_to_another()
   {
      NumberOrFraction number = 1;
      NumberOrFraction fraction = 1.5;
      NumberOrFractionClass numberOfClass = 1;
      NumberOrFractionClass fractionOfClass = 1.5;

      number.Value.Should().BeOfType<int>().Which.Should().Be(1);
      fraction.Value.Should().BeOfType<double>().Which.Should().Be(1.5);
      numberOfClass.Value.Should().BeOfType<int>().Which.Should().Be(1);
      fractionOfClass.Value.Should().BeOfType<double>().Which.Should().Be(1.5);
   }

   [Fact]
   public void Should_match_the_member_type_when_one_member_type_converts_implicitly_to_another()
   {
      NumberOrFraction number = 1;
      NumberOrFractionClass numberOfClass = 1;

      (number is int).Should().BeTrue();
      (number is double).Should().BeFalse();
      (numberOfClass is int).Should().BeTrue();
      (numberOfClass is double).Should().BeFalse();

      var result = number switch
      {
         int value => "number " + value,
         double value => "fraction " + value
      };

      result.Should().Be("number 1");
   }
}
