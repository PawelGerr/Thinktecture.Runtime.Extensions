using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
#if NET11_0_OR_GREATER
using System.Text.Json;
#endif

namespace Thinktecture.Runtime.Tests.CompilerUnions;

// The types in this file have no written attribute 'System.Runtime.CompilerServices.UnionAttribute', unless stated otherwise.
// The project compiles as C# 15, therefore the generator adds the attribute to every ad hoc union whose configuration fits a C# union.

[AdHocUnion<int, string>]
public partial struct AutoTextOrNumber;

[AdHocUnion<string, int>(T1IsNullableReferenceType = true)]
public partial class AutoNullableTextOrNumber;

[AdHocUnion<string, int>(T1IsNullableReferenceType = true)]
public partial struct AutoNullableTextOrNumberStruct;

[AdHocUnion<TypeParamRef1, string>]
public partial struct AutoValueOrText<T>;

[AdHocUnion<int, string>(SkipCSharpUnion = true)]
public partial struct SkippedTextOrNumber;

[AdHocUnion<int, string>]
[System.Runtime.CompilerServices.Union]
public partial struct WrittenTextOrNumber;

// A field named 'HasValue' is not read by the C# compiler, therefore the compiler reads 'Value' for patterns.
[AdHocUnion<string, int>]
public partial class WithHasValueField
{
   public readonly bool HasValue = false;
}

// A method named 'HasValue' is not read by the C# compiler, therefore the compiler reads 'Value' for patterns.
[AdHocUnion<string, int>]
public partial class WithHasValueMethod
{
   public bool HasValue() => false;
}

[AdHocUnion<Nothing, int>(T1IsStateless = true, DefaultValueHandling = UnionDefaultValueHandling.MapToFirstMember)]
public partial struct AutoNothingOrNumber;

public class AutomaticCompilerUnionTests
{
   private const string _UNION_ATTRIBUTE = "System.Runtime.CompilerServices.UnionAttribute";

   private static int CountUnionAttributes(Type type)
   {
      return type.GetCustomAttributesData().Count(a => a.AttributeType.FullName == _UNION_ATTRIBUTE);
   }

   [Theory]
   [InlineData(typeof(AutoTextOrNumber))]
   [InlineData(typeof(AutoNullableTextOrNumber))]
   [InlineData(typeof(AutoNullableTextOrNumberStruct))]
   [InlineData(typeof(AutoValueOrText<>))]
   public void Should_have_union_attribute_when_no_attribute_is_written(Type type)
   {
      CountUnionAttributes(type).Should().Be(1);
   }

   // The compiler rejects a second attribute (CS0579), so the build is the real check. The test documents that the generator adds no attribute here.
   [Fact]
   public void Should_have_exactly_one_union_attribute_when_attribute_is_written()
   {
      CountUnionAttributes(typeof(WrittenTextOrNumber)).Should().Be(1);
   }

   [Fact]
   public void Should_not_be_union_when_SkipCSharpUnion_is_true()
   {
      CountUnionAttributes(typeof(SkippedTextOrNumber)).Should().Be(0);
      typeof(SkippedTextOrNumber).GetProperty("HasValue").Should().BeNull();
   }

   [Fact]
   public void Should_hide_non_boxing_members_from_editor()
   {
      var hasValue = typeof(AutoTextOrNumber).GetProperty("HasValue", BindingFlags.Public | BindingFlags.Instance);
      var tryGetValueMethods = typeof(AutoTextOrNumber).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                                                       .Where(m => m.Name == "TryGetValue")
                                                       .ToList();

      hasValue.Should().NotBeNull();
      tryGetValueMethods.Should().HaveCount(2);

      MemberInfo[] members = [hasValue!, .. tryGetValueMethods];

      foreach (var member in members)
      {
         var attribute = member.GetCustomAttribute<EditorBrowsableAttribute>();

         attribute.Should().NotBeNull();
         attribute!.State.Should().Be(EditorBrowsableState.Never);
      }
   }

   [Fact]
   public void Should_match_member_types_with_patterns()
   {
      (((AutoTextOrNumber)5) is int).Should().BeTrue(); // Pattern on the union type: tests the content.

      Describe(5).Should().Be("number 5");
      Describe("five").Should().Be("text five");

      // The switch expression has no discard arm. CS8509 is an error in this project, so the compiler treats the type as a union.
      static string Describe(AutoTextOrNumber value)
      {
         return value switch
         {
            int number => $"number {number}", // Pattern on the union type: tests the content.
            string text => $"text {text}" // Pattern on the union type: tests the content.
         };
      }
   }

   [Fact]
   public void Should_test_content_when_class_union_holds_null()
   {
      AutoNullableTextOrNumber union = (string?)null;

      (union is null).Should().BeTrue(); // Pattern on the union type: tests the content, not the reference.
      ReferenceEquals(union, null).Should().BeFalse();
   }

   [Fact]
   public void Should_test_content_when_nullable_struct_union_holds_null()
   {
      AutoNullableTextOrNumberStruct? union = new AutoNullableTextOrNumberStruct((string?)null);

      (union is null).Should().BeTrue(); // Pattern on the union type: tests the content of the nullable value.
      union.HasValue.Should().BeTrue();
   }

   [Fact]
   public void Should_call_member_handler_when_content_is_null()
   {
      AutoNullableTextOrNumber union = (string?)null;

      var bySwitch = union.Switch(@string: static text => ReferenceEquals(text, null) ? "string null" : "string",
                                  int32: static _ => "number");

      bySwitch.Should().Be("string null");

      var byPattern = union switch
      {
         null => "null", // Pattern on the union type: tests the content, not the reference.
         string => "text", // Pattern on the union type: tests the content.
         int => "number" // Pattern on the union type: tests the content.
      };

      byPattern.Should().Be("null");
   }

   // 'Switch' on a null reference behaves as in version 10; the test documents the null cases of the docs.
   // The 'switch' expression is new: a null reference matches the 'null' arm of a C# union.
   [Fact]
   public void Should_throw_NullReferenceException_when_Switch_is_called_on_null_reference()
   {
      AutoNullableTextOrNumber? union = null;

      var act = () => union!.Switch(@string: static _ => "string", int32: static _ => "number");

      act.Should().Throw<NullReferenceException>();

      var byPattern = union switch
      {
         null => "null", // Pattern on the union type: a null reference also matches.
         string => "text", // Pattern on the union type: tests the content.
         int => "number" // Pattern on the union type: tests the content.
      };

      byPattern.Should().Be("null");
   }

   // '?.' and 'Switch' behave as in version 10; the test documents the null cases of the docs.
   [Fact]
   public void Should_return_fallback_when_null_conditional_Switch_is_used()
   {
      AutoNullableTextOrNumber? union = null;

      var result = union?.Switch(@string: static _ => "string", int32: static _ => "number") ?? "fallback";

      result.Should().Be("fallback");
   }

   [Fact]
   public void Should_throw_InvalidOperationException_when_Switch_is_called_on_default_struct()
   {
      // 'default(TUnion)' is a compile error for an ad hoc union struct (TTRESG047). An array element has the default value as well.
      var union = (new AutoNullableTextOrNumberStruct[1])[0];

      var act = () => union.Switch(@string: static _ => "string", int32: static _ => "number");

      act.Should().Throw<InvalidOperationException>();

      var byPattern = union switch
      {
         null => "null", // Pattern on the union type: tests the content.
         string => "text", // Pattern on the union type: tests the content.
         int => "number" // Pattern on the union type: tests the content.
      };

      byPattern.Should().Be("null");
   }

   [Fact]
   public void Should_call_first_member_handler_when_default_maps_to_first_member()
   {
      var union = (new AutoNothingOrNumber[1])[0];

      union.Switch(nothing: static _ => "nothing", int32: static _ => "number").Should().Be("nothing");

      var byPattern = union switch
      {
         Nothing => "Nothing", // Pattern on the union type: tests the content.
         int => "number" // Pattern on the union type: tests the content.
      };

      byPattern.Should().Be("Nothing");
   }

   [Fact]
   public void Should_read_Value_when_member_named_HasValue_is_no_property()
   {
      // Both types are C# unions, otherwise the patterns below would test the reference and pass for every type.
      CountUnionAttributes(typeof(WithHasValueField)).Should().Be(1);
      CountUnionAttributes(typeof(WithHasValueMethod)).Should().Be(1);

      WithHasValueField withField = "x";
      WithHasValueMethod withMethod = "x";

      (withField is null).Should().BeFalse(); // Pattern on the union type: reads 'Value', because the field is ignored.
      (withMethod is null).Should().BeFalse(); // Pattern on the union type: reads 'Value', because the method is ignored.
   }

#if NET11_0_OR_GREATER
   [Fact]
   public void Should_serialize_union_without_object_factory_natively()
   {
      JsonSerializer.Serialize((AutoTextOrNumber)5).Should().Be("5");
   }

   [Fact]
   public void Should_throw_when_serializing_skipped_union_without_object_factory()
   {
      var act = () => JsonSerializer.Serialize((SkippedTextOrNumber)5);

      act.Should().Throw<InvalidOperationException>();
   }
#endif
}
