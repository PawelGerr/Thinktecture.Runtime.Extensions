using System;
using System.Linq;
using Thinktecture.Runtime.Tests.TestAdHocUnions;

namespace Thinktecture.Runtime.Tests.AdHocUnions;

// The union has no obstacle, so only the setting keeps the attribute away on net11.0.
[AdHocUnion<string, int>(SkipCSharpUnion = true)]
public partial class SkippedCSharpUnionCandidate;

// The generator adds 'System.Runtime.CompilerServices.UnionAttribute' to an ad hoc union when the project compiles as C# 15
// and the attribute type exists. The test project compiles as C# 15 on net11.0 only.
public class AdHocUnionCSharpUnionAttributeTests
{
   [Theory]
   [InlineData(typeof(TestUnion_class_string_int))]
   [InlineData(typeof(TextOrNumberSerializable))]
   [InlineData(typeof(TestUnion_class_string_int_with_base_class))]
   [InlineData(typeof(TestUnion_struct_string_int))]
   public void Should_have_union_attribute_only_when_project_compiles_as_csharp_15(Type type)
   {
#if NET11_0_OR_GREATER
      HasUnionAttribute(type).Should().BeTrue();
#else
      HasUnionAttribute(type).Should().BeFalse();
#endif
   }

   [Fact]
   public void Should_not_have_union_attribute_when_SkipCSharpUnion_is_true()
   {
      HasUnionAttribute(typeof(SkippedCSharpUnionCandidate)).Should().BeFalse();
   }

   private static bool HasUnionAttribute(Type type)
   {
      return type.GetCustomAttributesData().Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.UnionAttribute");
   }
}
