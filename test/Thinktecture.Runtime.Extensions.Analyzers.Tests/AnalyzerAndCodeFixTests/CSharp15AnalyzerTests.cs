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

         [AdHocUnion<NativePet, int>]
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
      await AnalyzerVerifier<ThinktectureRuntimeExtensionsAnalyzer>.VerifyAnalyzerAsync(_CODE, [typeof(AdHocUnionAttribute<,>).Assembly]);
   }

   [Fact]
   public async Task Should_not_report_diagnostics_for_native_union_and_closed_type_when_verified_with_code_fix_verifier()
   {
      await CodeFixVerifier<ThinktectureRuntimeExtensionsAnalyzer, ThinktectureRuntimeExtensionsCodeFixProvider>.VerifyAnalyzerAsync(_CODE, [typeof(AdHocUnionAttribute<,>).Assembly]);
   }

   [Fact]
   public async Task Should_not_report_diagnostics_when_regular_union_is_closed()
   {
      var code = """

         using Thinktecture;

         namespace TestNamespace
         {
            [RegularUnion]
            public closed partial class ClassUnion
            {
               public sealed class First : ClassUnion;

               public closed class Second : ClassUnion
               {
                  private Second()
                  {
                  }

                  public sealed class Third : Second;
               }
            }

            [RegularUnion]
            public closed partial record RecordUnion
            {
               public sealed record First(string Name) : RecordUnion;
               public sealed record Second(int Number) : RecordUnion;
            }

            [RegularUnion]
            public closed partial record GenericUnion<T>
            {
               public sealed record First(T Value) : GenericUnion<T>;
               public sealed record Second(string Error) : GenericUnion<T>;
            }
         }
         """ + CSharp15Polyfills.Source;

      await AnalyzerVerifier<ThinktectureRuntimeExtensionsAnalyzer>.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_report_TTRESG054_when_closed_nested_class_has_non_private_constructor()
   {
      var code = """

         using Thinktecture;

         namespace TestNamespace
         {
            [RegularUnion]
            public closed partial class TestUnion
            {
               public sealed class First : TestUnion;

               public closed class {|#0:Second|} : TestUnion
               {
                  public sealed class Third : Second;
               }
            }
         }
         """ + CSharp15Polyfills.Source;

      var expected = AnalyzerVerifier<ThinktectureRuntimeExtensionsAnalyzer>.Diagnostic("TTRESG054").WithLocation(0).WithArguments("Second");
      await AnalyzerVerifier<ThinktectureRuntimeExtensionsAnalyzer>.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_report_TTRESG055_when_nested_record_is_closed()
   {
      var code = """

         using Thinktecture;

         namespace TestNamespace
         {
            [RegularUnion]
            public closed partial record TestUnion
            {
               public sealed record First : TestUnion;

               public closed record {|#0:Second|} : TestUnion
               {
                  public sealed record Third : Second;
               }
            }
         }
         """ + CSharp15Polyfills.Source;

      var expected = AnalyzerVerifier<ThinktectureRuntimeExtensionsAnalyzer>.Diagnostic("TTRESG055").WithLocation(0).WithArguments("Second");
      await AnalyzerVerifier<ThinktectureRuntimeExtensionsAnalyzer>.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }
}
