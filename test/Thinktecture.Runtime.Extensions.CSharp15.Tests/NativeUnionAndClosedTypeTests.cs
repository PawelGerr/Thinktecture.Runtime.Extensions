namespace Thinktecture.Runtime.Tests;

public sealed record Cat(string Name);

public sealed record Dog(string Name);

public union NativePet(Cat, Dog);

public closed record Shape;

public sealed record Circle(double Radius) : Shape;

public sealed record Square(double Side) : Shape;

[AdHocUnion<NativePet, int>]
public partial struct NativePetOrInt;

public class NativeUnionAndClosedTypeTests
{
   [Fact]
   public void Should_match_case_type_when_switching_over_native_union()
   {
      NativePet pet = new Dog("Rex");

      var result = pet switch
      {
         Cat cat => "cat " + cat.Name,
         Dog dog => "dog " + dog.Name
      };

      result.Should().Be("dog Rex");
   }

   [Fact]
   public void Should_match_derived_type_when_switching_over_closed_record()
   {
      Shape shape = new Circle(1);

      var result = shape switch
      {
         Circle => "circle",
         Square => "square"
      };

      result.Should().Be("circle");
   }

   [Fact]
   public void Should_switch_over_ad_hoc_union_when_member_is_native_union()
   {
      NativePet pet = new Cat("Tom");
      NativePetOrInt union = pet;

      var result = union.Switch(
         nativePet: p => p switch
         {
            Cat => "cat",
            Dog => "dog"
         },
         int32: _ => "int");

      result.Should().Be("cat");
   }
}
