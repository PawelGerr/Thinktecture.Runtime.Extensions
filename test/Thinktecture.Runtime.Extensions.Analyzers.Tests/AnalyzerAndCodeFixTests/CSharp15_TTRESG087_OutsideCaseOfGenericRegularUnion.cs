using System.Threading.Tasks;
using AnalyzerVerifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// ReSharper disable once InconsistentNaming
public class CSharp15_TTRESG087_OutsideCaseOfGenericRegularUnion
{
   private const string _HEADER = """

      using System;
      using Thinktecture;

      namespace TestNamespace
      {

      """;

   private const string _FOOTER = """

      }
      """;

   private const string _GENERIC_UNION = """
            [RegularUnion]
            public partial class Result<T>
            {
               protected {|#1:Result|}() { }

               public sealed class Success : Result<T>;
            }
         """;

   private const string _OUTSIDE_CASE = """

            public sealed class {|#0:X|} : Result<int>;
         """;

   private static string Source(string declarations, bool withPolyfill = true)
   {
      return _HEADER + declarations + _FOOTER + (withPolyfill ? CSharp15Polyfills.Source : "");
   }

   [Fact]
   public async Task Should_report_TTRESG087_when_class_outside_closed_generic_union_derives_from_it()
   {
      var expected = AnalyzerVerifier.Diagnostic("TTRESG087").WithLocation(0).WithArguments("X", "Result<T>");

      await AnalyzerVerifier.VerifyAnalyzerAsync(Source(_GENERIC_UNION + _OUTSIDE_CASE), [typeof(RegularUnionAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_not_report_TTRESG087_when_case_is_nested_in_generic_union()
   {
      await AnalyzerVerifier.VerifyAnalyzerAsync(Source(_GENERIC_UNION), [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_not_report_TTRESG087_when_generic_union_is_not_closed()
   {
      // Without the polyfill the union is not closed, so only the protected constructor is reported. TTRESG090 belongs to the coverage analyzer.
      var expected = AnalyzerVerifier.Diagnostic("TTRESG009").WithLocation(1).WithArguments("Result<T>");

      await AnalyzerVerifier.VerifyAnalyzerAsync(Source(_GENERIC_UNION + _OUTSIDE_CASE, withPolyfill: false), [typeof(RegularUnionAttribute).Assembly], expected);
   }
}
