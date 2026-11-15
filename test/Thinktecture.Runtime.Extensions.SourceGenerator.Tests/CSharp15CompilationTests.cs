using System.Linq;
using Microsoft.CodeAnalysis;

namespace Thinktecture.Runtime.Tests;

public class CSharp15CompilationTests : CompilationTestBase
{
   private const string _SOURCE = """

      namespace Thinktecture.Tests
      {
         public sealed record Cat(string Name);
         public sealed record Dog(string Name);
         public union NativePet(Cat, Dog);

         public closed record Shape;
         public sealed record Circle : Shape;
      }
      """ + CSharp15Polyfills.Source;

   [Fact]
   public void Should_expose_union_keyword_and_closed_modifier_as_text_when_source_is_compiled_with_compilation_test_base()
   {
      var compilation = CreateCompilation(_SOURCE);

      GetTypeSymbol(compilation, "Thinktecture.Tests.NativePet").TypeKind.Should().Be(TypeKind.Struct);
      GetTypeSymbol(compilation, "Thinktecture.Tests.Shape").IsAbstract.Should().BeTrue();

      // The product compiles against Roslyn 5.0.0 and can detect both features by text only.
      GetTypeDeclaration(_SOURCE, "NativePet").Keyword.ValueText.Should().Be("union");
      GetTypeDeclaration(_SOURCE, "Shape").Modifiers.Select(m => m.Text).Should().Contain("closed");
   }
}
