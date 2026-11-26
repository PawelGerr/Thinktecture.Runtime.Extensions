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

[AdHocUnion<int, string>]
[System.Runtime.CompilerServices.Union]
public partial struct TextOrNumber;

[AdHocUnion<Cat, Dog>(T1IsNullableReferenceType = true)]
[System.Runtime.CompilerServices.Union]
public partial class NullableCatOrDog;

[AdHocUnion<Cat, Dog>(T1IsNullableReferenceType = true, SkipCSharpUnion = true)]
public partial class NullableCatOrDogWithoutAttribute;

[AdHocUnion<Cat, Dog>(T1IsNullableReferenceType = true, T2IsNullableReferenceType = true)]
[System.Runtime.CompilerServices.Union]
public partial class NullableCatOrNullableDog;

[AdHocUnion<Nothing, int>(T1IsStateless = true, DefaultValueHandling = UnionDefaultValueHandling.MapToFirstMember)]
[System.Runtime.CompilerServices.Union]
public partial struct NothingOrNumber;

[AdHocUnion<int, string>]
[System.Runtime.CompilerServices.Union]
public ref partial struct RefTextOrNumber;

// The type parameter has no 'notnull' constraint on purpose. The project treats CS8603 as an error,
// so this type proves that the generated code has no nullable warning for a C# union.
[AdHocUnion<TypeParamRef1, string>]
[System.Runtime.CompilerServices.Union]
public partial struct ValueOrText<T>;

// 'int' implements 'IFormattable', so the member types overlap.
[AdHocUnion<IFormattable, int>]
[System.Runtime.CompilerServices.Union]
public partial class FormattableOrNumber;

#pragma warning disable TTRESG112 // The difference is the subject of the test.
[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)]
[System.Runtime.CompilerServices.Union]
public partial struct TextOrNumberWithoutConversion;
#pragma warning restore TTRESG112

[AdHocUnion<int, string>]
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

[AdHocUnion<int, long>]
[System.Runtime.CompilerServices.Union]
public partial struct NumberOrBigNumber;

[AdHocUnion<int?, string>(T2IsNullableReferenceType = true)]
[System.Runtime.CompilerServices.Union]
public partial struct NullableNumberOrNullableText;

// 'string' and 'Cat' share one backing field of type 'object'.
[AdHocUnion<string, Cat, int>]
[System.Runtime.CompilerServices.Union]
public partial struct TextOrCatOrNumber;

[AdHocUnion<int, string>(UseSingleBackingField = true)]
[System.Runtime.CompilerServices.Union]
public partial struct SingleFieldTextOrNumber;

// The stateless struct member is stored as a cached boxed default value.
[AdHocUnion<Nothing, int>(T1IsStateless = true, UseSingleBackingField = true)]
[System.Runtime.CompilerServices.Union]
public partial struct SingleFieldNothingOrNumber;

// The generator generates no 'TryGetValue' when the type declares a member with that name.
#pragma warning disable TTRESG112 // The difference is the subject of the test.
[AdHocUnion<int, string>]
[System.Runtime.CompilerServices.Union]
public partial struct TextOrNumberWithOwnTryGetValue
{
   public bool TryGetValue(out int value)
   {
      value = 42;
      return true;
   }
}
#pragma warning restore TTRESG112

public class UnionBaseWithHasValue
{
   public bool HasValue => false;
}

// The generator generates no 'HasValue' when a base class declares a member with that name.
#pragma warning disable TTRESG112 // The difference is the subject of the test.
[AdHocUnion<int, string>]
[System.Runtime.CompilerServices.Union]
public partial class TextOrNumberWithInheritedHasValue : UnionBaseWithHasValue;
#pragma warning restore TTRESG112

// The runtime converts 'int[]' and 'uint[]' into each other. The conversion rules of C# do not.
[AdHocUnion<int[], uint[]>]
[System.Runtime.CompilerServices.Union]
public partial class NumbersOrUnsignedNumbers;

public class AdHocUnionAsCompilerUnionTests
{
   private const int _ITERATIONS = 10_000;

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
   public void Should_return_false_from_HasValue_and_TryGetValue_when_struct_union_has_default_value()
   {
      var union = DefaultOf<TextOrNumber>();

      union.HasValue.Should().BeFalse();
      union.TryGetValue(out int number).Should().BeFalse();
      union.TryGetValue(out string? text).Should().BeFalse();
      number.Should().Be(0);
      text.Should().BeNull();
   }

   [Fact]
   public void Should_match_null_pattern_when_struct_union_has_default_value()
   {
      // This test pins the current behavior. It is not a guarantee of the library, except for the null pattern.
      var union = DefaultOf<TextOrNumber>();

      (union is null).Should().BeTrue(); // Pattern on the union type: tests the content, not the reference.
      (union is not null).Should().BeFalse(); // Pattern on the union type: tests the content, not the reference.
      (union is object).Should().BeFalse();
      (union is int).Should().BeFalse();
      (union is string).Should().BeFalse();
      (union is { }).Should().BeTrue();

      // A pattern for a type that is not a member type reads the property 'Value', which throws for the default value.
      var patternForOtherType = () => union is IComparable;
      patternForOtherType.Should().Throw<InvalidOperationException>();
   }

   [Fact]
   public void Should_reach_null_arm_when_struct_union_has_default_value()
   {
      Describe(DefaultOf<TextOrNumber>()).Should().Be("null");
      Describe(5).Should().Be("number 5");

      var act = () => DescribeWithoutNullArm(DefaultOf<TextOrNumber>());
      act.Should().Throw<System.Runtime.CompilerServices.SwitchExpressionException>();

      static string Describe(TextOrNumber value)
      {
         return value switch
         {
            int number => $"number {number}",
            string text => $"text {text}",
            null => "null" // Pattern on the union type: tests the content, not the reference.
         };
      }

      static string DescribeWithoutNullArm(TextOrNumber value)
      {
         return value switch
         {
            int number => $"number {number}",
            string text => $"text {text}"
         };
      }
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

   [Fact]
   public void Should_not_allocate_when_switch_expression_matches_value_type_member()
   {
      NumberOrBigNumber union = 5;
      long sum = 0;

      var before = GC.GetAllocatedBytesForCurrentThread();

      for (var i = 0; i < _ITERATIONS; i++)
      {
         sum += union switch
         {
            int number => number,
            long bigNumber => bigNumber
         };
      }

      var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

      sum.Should().Be(5 * _ITERATIONS);
      allocated.Should().BeLessThan(_ITERATIONS); // A boxed 'int' has 24 bytes.
   }

   [Fact]
   public void Should_not_allocate_when_patterns_test_struct_union_with_value_type_content()
   {
      TextOrNumber union = 5;
      var count = 0;

      var before = GC.GetAllocatedBytesForCurrentThread();

      for (var i = 0; i < _ITERATIONS; i++)
      {
         if (union is string)
            count += 100;

         if (union is int number)
            count += number;

         if (union is not null) // Pattern on the union type: tests the content, not the reference.
            count++;

         if (union is > 3)
            count++;
      }

      var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

      count.Should().Be(7 * _ITERATIONS);
      allocated.Should().BeLessThan(_ITERATIONS);
   }

   [Fact]
   public void Should_not_allocate_when_union_has_nullable_struct_member()
   {
      NullableNumberOrNullableText union = 5;
      var count = 0;

      var before = GC.GetAllocatedBytesForCurrentThread();

      for (var i = 0; i < _ITERATIONS; i++)
      {
         count += union switch
         {
            int number => number,
            string text => text.Length,
            null => 0 // Pattern on the union type: tests the content, not the reference.
         };
      }

      var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

      count.Should().Be(5 * _ITERATIONS);
      allocated.Should().BeLessThan(_ITERATIONS);
   }

   [Fact]
   public void Should_report_no_value_when_current_member_holds_null()
   {
      // 'IsX' tells the member. 'HasValue' and 'TryGetValue' tell the value.
      NullableNumberOrNullableText number = (int?)null;
      NullableNumberOrNullableText text = (string?)null;

      number.IsNullableOfInt32.Should().BeTrue();
      number.HasValue.Should().BeFalse();
      number.TryGetValue(out int _).Should().BeFalse();
      (number is null).Should().BeTrue(); // Pattern on the union type: tests the content, not the reference.
      (number is int).Should().BeFalse();

      text.IsString.Should().BeTrue();
      text.HasValue.Should().BeFalse();
      text.TryGetValue(out string? _).Should().BeFalse();
      (text is null).Should().BeTrue(); // Pattern on the union type: tests the content, not the reference.
      (text is string).Should().BeFalse();
   }

   [Fact]
   public void Should_get_value_when_nullable_members_hold_a_value()
   {
      NullableNumberOrNullableText number = 5;
      NullableNumberOrNullableText text = "five";

      number.HasValue.Should().BeTrue();
      number.TryGetValue(out int numberValue).Should().BeTrue();
      numberValue.Should().Be(5);
      number.TryGetValue(out string? _).Should().BeFalse();
      (number is int and 5).Should().BeTrue();

      text.HasValue.Should().BeTrue();
      text.TryGetValue(out string? textValue).Should().BeTrue();
      textValue.Should().Be("five");
      text.TryGetValue(out int _).Should().BeFalse();
      (text is string { Length: 4 }).Should().BeTrue();
   }

   [Fact]
   public void Should_match_member_type_when_reference_types_share_backing_field()
   {
      TextOrCatOrNumber text = "five";
      TextOrCatOrNumber cat = new Cat("Tom");
      TextOrCatOrNumber number = 5;

      Describe(text).Should().Be("text five");
      Describe(cat).Should().Be("cat Tom");
      Describe(number).Should().Be("number 5");

      cat.TryGetValue(out string? _).Should().BeFalse();
      cat.TryGetValue(out Cat? catValue).Should().BeTrue();
      catValue.Should().Be(new Cat("Tom"));
      cat.HasValue.Should().BeTrue();

      static string Describe(TextOrCatOrNumber value)
      {
         return value switch
         {
            string textValue => $"text {textValue}",
            Cat catValue => $"cat {catValue.Name}",
            int numberValue => $"number {numberValue}"
         };
      }
   }

   [Fact]
   public void Should_match_member_type_when_union_uses_single_backing_field()
   {
      SingleFieldTextOrNumber number = 5;
      SingleFieldTextOrNumber text = "five";
      var defaultValue = DefaultOf<SingleFieldTextOrNumber>();

      (number is int and 5).Should().BeTrue();
      (number is string).Should().BeFalse();
      (text is string and "five").Should().BeTrue();
      (text is int).Should().BeFalse();

      defaultValue.HasValue.Should().BeFalse();
      defaultValue.TryGetValue(out int _).Should().BeFalse();
      defaultValue.TryGetValue(out string? _).Should().BeFalse();
   }

   [Fact]
   public void Should_match_stateless_struct_member_when_union_uses_single_backing_field()
   {
      SingleFieldNothingOrNumber nothing = new Nothing();
      SingleFieldNothingOrNumber number = 5;

      (nothing is Nothing).Should().BeTrue();
      (nothing is int).Should().BeFalse();
      (nothing is null).Should().BeFalse(); // Pattern on the union type: tests the content, not the reference.
      (number is int and 5).Should().BeTrue();
      (number is Nothing).Should().BeFalse();
   }

   [Fact]
   public void Should_have_value_when_default_struct_maps_to_stateless_struct_member()
   {
      var union = DefaultOf<NothingOrNumber>();

      union.HasValue.Should().BeTrue();
      union.TryGetValue(out Nothing _).Should().BeTrue();
      union.TryGetValue(out int _).Should().BeFalse();
      (union is null).Should().BeFalse(); // Pattern on the union type: tests the content, not the reference.
   }

   [Fact]
   public void Should_call_TryGetValue_of_the_type_when_type_declares_it()
   {
      // The declared method always returns 42. The pattern for 'string' reads the property 'Value', because no 'TryGetValue' is generated.
      TextOrNumberWithOwnTryGetValue union = "five";

      (union is int number ? number : 0).Should().Be(42);
      (union is string).Should().BeTrue();
      union.HasValue.Should().BeTrue();
   }

   [Fact]
   public void Should_read_inherited_HasValue_when_base_class_declares_it()
   {
      // The inherited property always returns false, so the null pattern matches although the union holds a value.
      TextOrNumberWithInheritedHasValue union = 5;

      union.TryGetValue(out int _).Should().BeTrue();
      (union is int and 5).Should().BeTrue();
      (union is null).Should().BeTrue(); // Pattern on the union type: tests the content, not the reference.
   }

   [Fact]
   public void Should_match_only_the_member_type_when_runtime_converts_array_types()
   {
      // This test pins the current behavior. It is not a guarantee of the library.
      NumbersOrUnsignedNumbers union = new[] { 1, 2 };

      (union is int[]).Should().BeTrue();
      (union is uint[]).Should().BeFalse();
      (union.Value is uint[]).Should().BeTrue();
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
