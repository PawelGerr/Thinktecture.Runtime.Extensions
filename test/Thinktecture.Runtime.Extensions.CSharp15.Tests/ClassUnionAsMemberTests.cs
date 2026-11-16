namespace Thinktecture.Runtime.Tests.CompilerUnions;

// These tests use a class union with 'System.Runtime.CompilerServices.UnionAttribute' as a member of a complex value object and of another ad hoc union.
// The generated code of the outer type must test the member for a null reference and not for null content: the factory accepts a union that holds null, and the equality calls the 'Equals' of the union.
[ComplexValueObject]
public partial class PetOwner
{
   public NullableCatOrNullableDog Pet { get; }
}

// One reference type member, so the union holds the pet in a typed backing field.
[AdHocUnion<NullableCatOrNullableDog, int>]
public partial class PetOrNumber;

public class ClassUnionAsMemberTests
{
   [Fact]
   public void Should_create_complex_value_object_when_class_union_member_holds_null()
   {
      var owner = PetOwner.Create((Cat?)null);

      owner.Pet.IsCat.Should().BeTrue();
   }

   [Fact]
   public void Should_not_be_equal_when_complex_value_objects_hold_class_unions_with_null_of_different_members()
   {
      var cat = PetOwner.Create((Cat?)null);
      var dog = PetOwner.Create((Dog?)null);

      cat.Equals(dog).Should().BeFalse();
      (cat == dog).Should().BeFalse();
      (cat != dog).Should().BeTrue();
   }

   [Fact]
   public void Should_be_equal_when_complex_value_objects_hold_class_unions_with_null_of_the_same_member()
   {
      var first = PetOwner.Create((Cat?)null);
      var second = PetOwner.Create((Cat?)null);

      first.Equals(second).Should().BeTrue();
      (first == second).Should().BeTrue();
      first.GetHashCode().Should().Be(second.GetHashCode());
   }

   [Fact]
   public void Should_not_be_equal_when_outer_unions_hold_class_unions_with_null_of_different_members()
   {
      PetOrNumber cat = (NullableCatOrNullableDog)(Cat?)null;
      PetOrNumber dog = (NullableCatOrNullableDog)(Dog?)null;

      cat.Equals(dog).Should().BeFalse();
      (cat == dog).Should().BeFalse();
      (cat != dog).Should().BeTrue();
   }

   [Fact]
   public void Should_be_equal_when_outer_unions_hold_class_unions_with_null_of_the_same_member()
   {
      PetOrNumber first = (NullableCatOrNullableDog)(Cat?)null;
      PetOrNumber second = (NullableCatOrNullableDog)(Cat?)null;

      first.Equals(second).Should().BeTrue();
      (first == second).Should().BeTrue();
      first.GetHashCode().Should().Be(second.GetHashCode());
   }
}
