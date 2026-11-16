using System.Linq;
using Microsoft.CodeAnalysis;

#nullable enable

namespace Thinktecture.Runtime.Tests.TypeSymbolExtensionsTests;

// The sources of this class use the generic UnionAttribute on purpose.
public class GenericUnionAttributeRecognition : CompilationTestBase
{
   private (INamedTypeSymbol Type, INamedTypeSymbol AttributeType) GetSymbols(string typeArguments)
   {
      var source = $@"
using System;
using Thinktecture;

namespace Test;

[Union<{typeArguments}>]
public partial class MyUnion;
";
      var compilation = CreateCompilation(source, additionalReferences: [typeof(ComplexValueObjectAttribute).Assembly.Location]);
      var type = GetTypeSymbol(compilation, "Test.MyUnion");

      return (type, type.GetAttributes().Single().AttributeClass!);
   }

   [Theory]
   [InlineData("string, int", "Thinktecture.UnionAttribute<string, int>")]
   [InlineData("string, int, bool", "Thinktecture.UnionAttribute<string, int, bool>")]
   [InlineData("string, int, bool, Guid", "Thinktecture.UnionAttribute<string, int, bool, System.Guid>")]
   [InlineData("string, int, bool, Guid, char", "Thinktecture.UnionAttribute<string, int, bool, System.Guid, char>")]
   public void Should_recognize_generic_UnionAttribute_as_ad_hoc_union_attribute(string typeArguments, string expectedAttributeType)
   {
      var (type, attributeType) = GetSymbols(typeArguments);

      attributeType.ToDisplayString().Should().Be(expectedAttributeType);

      attributeType.IsAdHocUnionAttribute().Should().BeTrue();
      attributeType.IsAnyUnionAttribute().Should().BeTrue();
      attributeType.IsThinktectureComponentAttribute().Should().BeTrue();
      attributeType.IsRegularUnionAttribute().Should().BeFalse();

      type.IsAdHocUnionType(out var adHocUnionAttribute).Should().BeTrue();
      adHocUnionAttribute!.AttributeClass!.Name.Should().Be("UnionAttribute");
      type.IsAnyUnionType(out var unionAttribute).Should().BeTrue();
      unionAttribute!.AttributeClass!.Name.Should().Be("UnionAttribute");
      type.IsAnyUnionType().Should().BeTrue();
   }

   [Fact]
   public void Should_not_recognize_generic_AdHocUnionAttribute_in_other_namespace()
   {
      var source = @"
namespace Other
{
   public sealed class AdHocUnionAttribute<T1, T2> : System.Attribute;
}

namespace Test
{
   [Other.AdHocUnion<string, int>]
   public partial class MyUnion;
}
";
      var compilation = CreateCompilation(source);
      var type = GetTypeSymbol(compilation, "Test.MyUnion");
      var attributeType = type.GetAttributes().Single().AttributeClass;

      attributeType.IsAdHocUnionAttribute().Should().BeFalse();
      attributeType.IsAnyUnionAttribute().Should().BeFalse();
      attributeType.IsThinktectureComponentAttribute().Should().BeFalse();
      type.IsAdHocUnionType(out _).Should().BeFalse();
      type.IsAnyUnionType().Should().BeFalse();
   }

   // The generic UnionAttribute is not obsolete. The compiler reports no diagnostic for its use.
   [Fact]
   public void Should_not_report_compiler_diagnostic_when_generic_UnionAttribute_is_used()
   {
      var source = @"
using Thinktecture;

namespace Test;

[Union<string, int>]
public partial class MyUnion;

[AdHocUnion<string, int>]
public partial class MyAdHocUnion;

[AdHocUnion(typeof(string), typeof(int))]
public partial class MyNonGenericAdHocUnion;
";
      var compilation = CreateCompilation(source, additionalReferences: [typeof(ComplexValueObjectAttribute).Assembly.Location]);

      compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(d => d.Severity != DiagnosticSeverity.Hidden).Should().BeEmpty();
   }
}
