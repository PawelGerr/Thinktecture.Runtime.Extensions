using System.Threading.Tasks;
using AnalyzerVerifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// A file-local case gets TTRESG088 only, and no TTRESG056, also when the union is 'public'.
// ReSharper disable once InconsistentNaming
public class CSharp15_TTRESG088_FileLocalCaseOfClosedRegularUnion
{
   private const string _HEADER = """

      using System;
      using Thinktecture;

      namespace TestNamespace
      {
         [RegularUnion]
         {{UNION_ACCESSIBILITY}} partial class Result
         {
            public sealed class Success : Result;
         }

      """;

   private const string _FOOTER = """

      }
      """;

   private static string Source(string declarations, string unionAccessibility = "internal")
   {
      return _HEADER.Replace("{{UNION_ACCESSIBILITY}}", unionAccessibility) + declarations + _FOOTER + CSharp15Polyfills.Source;
   }

   [Fact]
   public async Task Should_report_TTRESG088_when_file_local_class_derives_from_closed_union()
   {
      var code = Source("""
            file sealed class {|#0:X|} : Result;
         """);
      var expected = AnalyzerVerifier.Diagnostic("TTRESG088").WithLocation(0).WithArguments("X", "Result");

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_report_only_TTRESG088_when_file_local_class_derives_from_public_closed_union()
   {
      var code = Source("""
            file sealed class {|#0:X|} : Result;
         """,
                        unionAccessibility: "public");
      var expected = AnalyzerVerifier.Diagnostic("TTRESG088").WithLocation(0).WithArguments("X", "Result");

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_report_TTRESG088_when_case_is_nested_in_file_local_type()
   {
      var code = Source("""
            file static class Container
            {
               public sealed class {|#0:X|} : Result;
            }
         """);
      var expected = AnalyzerVerifier.Diagnostic("TTRESG088").WithLocation(0).WithArguments("X", "Result");

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_not_report_when_file_local_class_derives_from_unrelated_type()
   {
      var code = Source("""
            public class Other;

            file sealed class X : Other;
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly]);
   }
}
