using System.Threading.Tasks;
using Thinktecture.CodeAnalysis.CodeFixes;
using Thinktecture.CodeAnalysis.Diagnostics;
using Thinktecture.Runtime.Tests.Verifiers;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

public class CSharp15AnalyzerTests
{
   private const string _CODE = """

      using Thinktecture;

      namespace TestNamespace
      {
         public sealed record Cat(string Name);
         public sealed record Dog(string Name);
         public union NativePet(Cat, Dog);

         public closed record Shape;
         public sealed record Circle : Shape;

         [Union<NativePet, int>]
         public partial struct TestUnion;

         public static class Usage
         {
            public static string Describe(NativePet pet) => pet switch { Cat => "cat", Dog => "dog" };
            public static string Describe(Shape shape) => shape switch { Circle => "circle" };
         }
      }
      """ + CSharp15Polyfills.Source;

   [Fact]
   public async Task Should_not_report_diagnostics_for_native_union_and_closed_type_when_verified_with_analyzer_verifier()
   {
      await AnalyzerVerifier<ThinktectureRuntimeExtensionsAnalyzer>.VerifyAnalyzerAsync(_CODE, [typeof(UnionAttribute<,>).Assembly]);
   }

   [Fact]
   public async Task Should_not_report_diagnostics_for_native_union_and_closed_type_when_verified_with_code_fix_verifier()
   {
      await CodeFixVerifier<ThinktectureRuntimeExtensionsAnalyzer, ThinktectureRuntimeExtensionsCodeFixProvider>.VerifyAnalyzerAsync(_CODE, [typeof(UnionAttribute<,>).Assembly]);
   }
}
