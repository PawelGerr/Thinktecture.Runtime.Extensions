using System;
using System.Collections.Generic;
#if NET11_0_OR_GREATER
using System.Text.Json;
#endif

namespace Thinktecture.Runtime.Tests.CompilerUnions;

// The types in this file are ad hoc unions that are C# 15 unions as well, because they have the attribute
// 'System.Runtime.CompilerServices.UnionAttribute'. The attribute is written in full, because the short form '[Union]'
// binds to 'Thinktecture.UnionAttribute' inside the namespace 'Thinktecture'.

public readonly struct Nothing;

[Union<int, string>]
[System.Runtime.CompilerServices.Union]
public partial struct TextOrNumber;

[Union<Cat, Dog>(T1IsNullableReferenceType = true)]
[System.Runtime.CompilerServices.Union]
public partial class NullableCatOrDog;

[Union<Cat, Dog>(T1IsNullableReferenceType = true)]
public partial class NullableCatOrDogWithoutAttribute;

[Union<Cat, Dog>(T1IsNullableReferenceType = true, T2IsNullableReferenceType = true)]
[System.Runtime.CompilerServices.Union]
public partial class NullableCatOrNullableDog;

[Union<Nothing, int>(T1IsStateless = true, DefaultValueHandling = UnionDefaultValueHandling.MapToFirstMember)]
[System.Runtime.CompilerServices.Union]
public partial struct NothingOrNumber;

[Union<int, string>]
[System.Runtime.CompilerServices.Union]
public ref partial struct RefTextOrNumber;

// The type parameter has no 'notnull' constraint on purpose. The project treats CS8603 as an error,
// so this type proves that the generated code has no nullable warning for a C# union.
[Union<TypeParamRef1, string>]
[System.Runtime.CompilerServices.Union]
public partial struct ValueOrText<T>;

// 'int' implements 'IFormattable', so the member types overlap.
[Union<IFormattable, int>]
[System.Runtime.CompilerServices.Union]
public partial class FormattableOrNumber;

#pragma warning disable TTRESG112 // The difference is the subject of the test.
[Union<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)]
[System.Runtime.CompilerServices.Union]
public partial struct TextOrNumberWithoutConversion;
#pragma warning restore TTRESG112

[Union<int, string>]
[System.Runtime.CompilerServices.Union]
[ObjectFactory<string>(UseForSerialization = SerializationFrameworks.SystemTextJson)]
public partial struct TaggedTextOrNumber
{
   public static ValidationError? Validate(string? value, IFormatProvider? provider, out TaggedTextOrNumber item)
   {
      if (!ReferenceEquals(value, null) && value.StartsWith("i:", StringComparison.Ordinal))
      {
         item = Int32.Parse(value[2..], provider);
         return null;
      }

      item = value ?? String.Empty;
      return null;
   }

   public string ToValue()
   {
      return Switch(int32: static i => $"i:{i}", @string: static s => s);
   }
}

public class AdHocUnionAsCompilerUnionTests
{
   // 'default(TUnion)' is a compile error for an ad hoc union struct (TTRESG047). An array element has the default value as well.
   private static T DefaultOf<T>()
      where T : struct
   {
      return (new T[1])[0];
   }

   [Fact]
   public void Should_be_equal_when_class_unions_hold_null_of_the_same_member()
   {
      NullableCatOrDog first = (Cat?)null;
      NullableCatOrDog second = (Cat?)null;

      first.Equals(second).Should().BeTrue();
      (first == second).Should().BeTrue();
      (first != second).Should().BeFalse();
      Equals(first, second).Should().BeTrue();
      first.GetHashCode().Should().Be(second.GetHashCode());
   }

   [Fact]
   public void Should_not_be_equal_to_null_reference_when_class_union_holds_null()
   {
      NullableCatOrDog union = (Cat?)null;
      NullableCatOrDog? nullReference = null;

      (union == nullReference).Should().BeFalse();
      (nullReference == union).Should().BeFalse();
      (union != nullReference).Should().BeTrue();
      union.Equals(nullReference).Should().BeFalse();
      (nullReference == null).Should().BeTrue();
   }

   [Fact]
   public void Should_not_be_equal_when_class_unions_hold_null_of_different_members()
   {
      NullableCatOrNullableDog cat = (Cat?)null;
      NullableCatOrNullableDog dog = (Dog?)null;

      (cat == dog).Should().BeFalse();
      cat.Equals(dog).Should().BeFalse();
   }

   [Fact]
   public void Should_keep_one_instance_in_hash_set_when_class_unions_hold_equal_null()
   {
      NullableCatOrDog first = (Cat?)null;
      NullableCatOrDog second = (Cat?)null;
      NullableCatOrDog third = new Dog("Rex");

      new HashSet<NullableCatOrDog> { first, second, third }.Should().HaveCount(2);
   }

   [Fact]
   public void Should_compare_class_unions_the_same_way_when_union_has_no_attribute()
   {
      NullableCatOrDogWithoutAttribute first = (Cat?)null;
      NullableCatOrDogWithoutAttribute second = (Cat?)null;
      NullableCatOrDogWithoutAttribute third = new Dog("Rex");
      NullableCatOrDogWithoutAttribute? nullReference = null;

      first.Equals(second).Should().BeTrue();
      (first == second).Should().BeTrue();
      (first == nullReference).Should().BeFalse();
      (nullReference == first).Should().BeFalse();
      (first == third).Should().BeFalse();
      new HashSet<NullableCatOrDogWithoutAttribute> { first, second, third }.Should().HaveCount(2);
   }

   [Fact]
   public void Should_match_member_type_when_switching_over_struct_union()
   {
      Describe(5).Should().Be("number 5");
      Describe("five").Should().Be("text five");

      static string Describe(TextOrNumber value)
      {
         return value switch
         {
            int number => $"number {number}",
            string text => $"text {text}"
         };
      }
   }

   [Fact]
   public void Should_match_type_and_property_patterns_when_union_is_a_class()
   {
      NullableCatOrDog union = new Dog("Rex");

      (union is Dog).Should().BeTrue();
      (union is Cat).Should().BeFalse();
      (union is Dog { Name: "Rex" }).Should().BeTrue();

      var result = union switch
      {
         Cat cat => "cat " + cat.Name,
         Dog dog => "dog " + dog.Name,
         null => "null" // Pattern on the union type: tests the content, not the reference.
      };

      result.Should().Be("dog Rex");
   }

   [Fact]
   public void Should_test_the_content_when_null_patterns_are_used_on_class_union()
   {
      NullableCatOrDog union = (Cat?)null;

      (union is null).Should().BeTrue(); // Pattern on the union type: tests the content, not the reference.
      (union is not null).Should().BeFalse(); // Pattern on the union type: tests the content, not the reference.
      (union is object).Should().BeFalse();
      (union is { }).Should().BeTrue();
      ReferenceEquals(union, null).Should().BeFalse();
   }

   [Fact]
   public void Should_match_null_pattern_when_class_union_is_null_reference()
   {
      NullableCatOrDog? union = null;

      (union is null).Should().BeTrue(); // Pattern on the union type: a null reference also matches.
      (union is { }).Should().BeFalse();
      (union is Dog).Should().BeFalse();
   }

   [Fact]
   public void Should_not_match_member_type_when_union_is_boxed()
   {
      TextOrNumber union = 5;
      object boxed = union;

      (boxed is int).Should().BeFalse();
      (boxed is TextOrNumber).Should().BeTrue();
   }

   [Fact]
   public void Should_throw_when_content_pattern_is_used_on_default_struct()
   {
      // This test pins the current behavior. It is not a guarantee of the library.
      var union = DefaultOf<TextOrNumber>();

      var act = () => union is int;

      act.Should().Throw<InvalidOperationException>();
      (union is { }).Should().BeTrue();
   }

   [Fact]
   public void Should_match_first_member_when_default_struct_maps_to_stateless_struct_member()
   {
      var union = DefaultOf<NothingOrNumber>();

      (union is Nothing).Should().BeTrue();
      (union is int).Should().BeFalse();

      NothingOrNumber number = 5;
      (number is int).Should().BeTrue();
   }

   [Fact]
   public void Should_match_member_type_when_switching_over_ref_struct_union()
   {
      RefTextOrNumber union = "five";

      var result = union switch
      {
         int number => $"number {number}",
         string text => $"text {text}"
      };

      result.Should().Be("text five");
   }

   [Fact]
   public void Should_match_type_parameter_member_when_union_is_generic()
   {
      Describe<int>(5).Should().Be("value 5");
      Describe<int>("five").Should().Be("text five");

      static string Describe<T>(ValueOrText<T> value)
      {
         return value switch
         {
            T item => $"value {item}",
            string text => $"text {text}",
            null => "null" // Pattern on the union type: tests the content, not the reference.
         };
      }
   }

   [Fact]
   public void Should_match_by_runtime_type_when_member_types_overlap()
   {
      // Switch uses the member, a pattern uses the runtime type of the value.
      var union = FormattableOrNumber.CreateIFormattable(5);

      var bySwitch = union.Switch(iFormattable: static _ => "formattable", int32: static _ => "number");
      var byPattern = union switch
      {
         int => "number",
         IFormattable => "formattable"
      };

      bySwitch.Should().Be("formattable");
      byPattern.Should().Be("number");
   }

   [Fact]
   public void Should_convert_implicitly_when_ConversionFromValue_is_None()
   {
      // The compiler adds a union conversion for every public constructor with one parameter.
      TextOrNumberWithoutConversion union = 5;

      union.IsInt32.Should().BeTrue();
   }

#if NET11_0_OR_GREATER
   [Fact]
   public void Should_serialize_member_value_when_union_has_no_json_converter()
   {
      // System.Text.Json of .NET 11 handles a C# union on its own.
      JsonSerializer.Serialize<TextOrNumber>(5).Should().Be("5");
      JsonSerializer.Deserialize<TextOrNumber>("\"i:7\"").AsString.Should().Be("i:7");
   }

   [Fact]
   public void Should_deserialize_default_struct_when_json_is_null_and_union_has_no_json_converter()
   {
      var union = JsonSerializer.Deserialize<TextOrNumber>("null");

      var act = () => union.Value;

      act.Should().Throw<InvalidOperationException>();
   }

   [Fact]
   public void Should_use_object_factory_when_union_has_json_converter()
   {
      JsonSerializer.Serialize<TaggedTextOrNumber>(5).Should().Be("\"i:5\"");
      JsonSerializer.Deserialize<TaggedTextOrNumber>("\"i:7\"").AsInt32.Should().Be(7);
   }
#endif
}
