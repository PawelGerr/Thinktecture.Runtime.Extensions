using System;

namespace Thinktecture.Runtime.Tests;

public sealed record Parcel(string Id);

public sealed record Letter(string Id);

// Every kind of Thinktecture type is nested in a C# 15 union declaration.
// The build of this project proves that the source generators render the containing type as 'partial union'.
public partial union Shipment(Parcel, Letter)
{
   [SmartEnum<int>]
   public partial class Priority
   {
      public static readonly Priority Low = new(1);
      public static readonly Priority High = new(2);
   }

   [ValueObject<int>]
   public partial struct Weight;

   [ComplexValueObject]
   public partial class Dimensions
   {
      public int Width { get; }
      public int Height { get; }
   }

   [AdHocUnion<string, int>]
   public partial class Reference;

   [RegularUnion]
   public abstract partial record Status
   {
      public sealed record Delivered : Status;

      public sealed record Lost(string Reason) : Status;
   }

   [ObjectFactory<string>]
   public partial class Label
   {
      public string Text { get; }

      private Label(string text)
      {
         Text = text;
      }

      public static ValidationError? Validate(string? value, IFormatProvider? provider, out Label? item)
      {
         if (String.IsNullOrWhiteSpace(value))
         {
            item = null;
            return new ValidationError("The label must not be empty.");
         }

         item = new Label(value);
         return null;
      }
   }
}

public sealed record OutcomeError(string Message);

public partial union Outcome<T>(T, OutcomeError)
   where T : class
{
   [ValueObject<int>]
   public partial struct Code;
}

public class NestedInNativeUnionTests
{
   [Fact]
   public void Should_match_case_type_when_union_declaration_contains_thinktecture_types()
   {
      Shipment shipment = new Letter("L1");

      var result = shipment switch
      {
         Parcel parcel => "parcel " + parcel.Id,
         Letter letter => "letter " + letter.Id
      };

      result.Should().Be("letter L1");
   }

   [Fact]
   public void Should_compare_by_key_when_value_object_is_nested_in_union_declaration()
   {
      Shipment.Weight.Create(5).Should().Be(Shipment.Weight.Create(5));
      Shipment.Weight.Create(5).Should().NotBe(Shipment.Weight.Create(6));
   }

   [Fact]
   public void Should_find_item_by_key_when_smart_enum_is_nested_in_union_declaration()
   {
      Shipment.Priority.Get(2).Should().BeSameAs(Shipment.Priority.High);
      Shipment.Priority.Items.Should().Equal(Shipment.Priority.Low, Shipment.Priority.High);
   }

   [Fact]
   public void Should_compare_by_members_when_complex_value_object_is_nested_in_union_declaration()
   {
      Shipment.Dimensions.Create(1, 2).Should().Be(Shipment.Dimensions.Create(1, 2));
      Shipment.Dimensions.Create(1, 2).Should().NotBe(Shipment.Dimensions.Create(1, 3));
   }

   [Fact]
   public void Should_switch_over_member_types_when_ad_hoc_union_is_nested_in_union_declaration()
   {
      Shipment.Reference reference = 42;

      var result = reference.Switch(@string: s => "text " + s,
                                    int32: i => "number " + i);

      result.Should().Be("number 42");
   }

   [Fact]
   public void Should_switch_over_derived_types_when_regular_union_is_nested_in_union_declaration()
   {
      Shipment.Status status = new Shipment.Status.Lost("flood");

      var result = status.Switch(delivered: _ => "delivered",
                                 lost: lost => "lost: " + lost.Reason);

      result.Should().Be("lost: flood");
   }

   [Fact]
   public void Should_parse_value_when_object_factory_type_is_nested_in_union_declaration()
   {
      Shipment.Label.Parse("fragile", null).Text.Should().Be("fragile");
      Shipment.Label.TryParse(" ", null, out _).Should().BeFalse();
   }

   [Fact]
   public void Should_create_value_object_when_it_is_nested_in_generic_union_declaration()
   {
      Outcome<string>.Code.Create(7).Should().Be(Outcome<string>.Code.Create(7));

      Outcome<string> outcome = new OutcomeError("failed");

      var result = outcome switch
      {
         string text => text,
         OutcomeError error => "error " + error.Message
      };

      result.Should().Be("error failed");
   }
}
