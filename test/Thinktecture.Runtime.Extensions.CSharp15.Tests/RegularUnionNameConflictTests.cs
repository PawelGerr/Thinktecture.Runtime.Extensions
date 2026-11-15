using System.Runtime.CompilerServices;
using Thinktecture;

// This file imports 'Thinktecture' and 'System.Runtime.CompilerServices', and the union is declared outside the
// namespace 'Thinktecture'. In this setup the unqualified attribute '[Union]' is ambiguous (CS0104), because both
// namespaces contain a 'UnionAttribute'. '[RegularUnion]' has no such conflict.
namespace RegularUnionNameConflict
{
   [RegularUnion]
   public partial class Shape
   {
      public sealed class Circle : Shape;

      public sealed class Square : Shape;
   }

   // Keeps the import of 'System.Runtime.CompilerServices' in use.
   public static class CompilerServicesUsage
   {
      public static string GetCallerName([CallerMemberName] string name = "") => name;
   }
}

namespace Thinktecture.Runtime.Tests
{
   public class RegularUnionNameConflictTests
   {
      [Fact]
      public void Should_generate_code_when_file_imports_Thinktecture_and_CompilerServices()
      {
         RegularUnionNameConflict.Shape shape = new RegularUnionNameConflict.Shape.Square();

         shape.Map(circle: "circle", square: "square").Should().Be("square");
         RegularUnionNameConflict.CompilerServicesUsage.GetCallerName().Should().Be(nameof(Should_generate_code_when_file_imports_Thinktecture_and_CompilerServices));
      }
   }
}
