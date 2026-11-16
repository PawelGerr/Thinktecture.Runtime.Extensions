using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

#nullable enable

namespace Thinktecture.Runtime.Tests.TypeSymbolExtensionsTests;

public class RegularUnionAttributeRecognition : CompilationTestBase
{
   private const string _SOURCE = @"
using Thinktecture;

namespace Test;

[RegularUnion]
public partial class MyUnion
{
   public sealed class First : MyUnion;
}
";

   private (INamedTypeSymbol Type, INamedTypeSymbol AttributeType) GetSymbols()
   {
      var compilation = CreateCompilation(_SOURCE, additionalReferences: [typeof(ComplexValueObjectAttribute).Assembly.Location]);
      var type = GetTypeSymbol(compilation, "Test.MyUnion");

      return (type, type.GetAttributes().Single().AttributeClass!);
   }

   [Fact]
   public void Should_bind_to_RegularUnionAttribute()
   {
      GetSymbols().AttributeType.ToDisplayString().Should().Be("Thinktecture.RegularUnionAttribute");
   }

   [Fact]
   public void IsRegularUnionAttribute_returns_true_for_RegularUnionAttribute()
   {
      GetSymbols().AttributeType.IsRegularUnionAttribute().Should().BeTrue();
   }

   [Fact]
   public void IsAnyUnionAttribute_returns_true_for_RegularUnionAttribute()
   {
      GetSymbols().AttributeType.IsAnyUnionAttribute().Should().BeTrue();
   }

   [Fact]
   public void IsThinktectureComponentAttribute_returns_true_for_RegularUnionAttribute()
   {
      GetSymbols().AttributeType.IsThinktectureComponentAttribute().Should().BeTrue();
   }

   [Fact]
   public void IsAdHocUnionAttribute_returns_false_for_RegularUnionAttribute()
   {
      GetSymbols().AttributeType.IsAdHocUnionAttribute().Should().BeFalse();
   }

   [Fact]
   public void IsAnyUnionType_returns_true_for_type_with_RegularUnionAttribute()
   {
      var type = GetSymbols().Type;

      type.IsAnyUnionType(out var attribute).Should().BeTrue();
      attribute!.AttributeClass!.Name.Should().Be("RegularUnionAttribute");
      type.IsAnyUnionType().Should().BeTrue();
   }

   [Fact]
   public void IsAdHocUnionType_returns_false_for_type_with_RegularUnionAttribute()
   {
      GetSymbols().Type.IsAdHocUnionType(out _).Should().BeFalse();
   }

   [Fact]
   public void IsRegularUnionAttribute_returns_false_for_RegularUnionAttribute_in_other_namespace()
   {
      var src = @"
namespace Other
{
   public sealed class RegularUnionAttribute : System.Attribute;
}

namespace Test
{
   [Other.RegularUnion]
   public partial class MyUnion;
}
";
      var compilation = CreateCompilation(src);
      var attributeType = GetTypeSymbol(compilation, "Test.MyUnion").GetAttributes().Single().AttributeClass;

      attributeType.IsRegularUnionAttribute().Should().BeFalse();
      attributeType.IsAnyUnionAttribute().Should().BeFalse();
      attributeType.IsThinktectureComponentAttribute().Should().BeFalse();
   }

   // The non-generic UnionAttribute is not obsolete. The compiler reports no diagnostic for its use.
   [Fact]
   public void Should_not_report_compiler_diagnostic_when_UnionAttribute_is_used()
   {
      var src = @"
using Thinktecture;

namespace Test;

[Union]
public partial class MyUnion;

[AdHocUnion<string, int>]
public partial class MyAdHocUnion;
";
      var compilation = CreateCompilation(src, additionalReferences: [typeof(ComplexValueObjectAttribute).Assembly.Location]);

      compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(d => d.Severity != DiagnosticSeverity.Hidden).Should().BeEmpty();
   }
}
