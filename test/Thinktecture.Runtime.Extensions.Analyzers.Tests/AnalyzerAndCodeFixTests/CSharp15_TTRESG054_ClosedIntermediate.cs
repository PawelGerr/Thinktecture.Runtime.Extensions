using System.Threading.Tasks;
using AnalyzerVerifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// A closed intermediate gets no TTRESG054 and no TTRESG055; an intermediate that is not closed keeps both rules.
// ReSharper disable once InconsistentNaming
public class CSharp15_TTRESG054_ClosedIntermediate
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

   private const string _UNION_WITH_NESTED_UNION = """
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class First : TestUnion;

               [RegularUnion]
               public partial class {|#0:Failure|} : TestUnion
               {
                  public {|#1:Failure|}() { }

                  public sealed class NotFound : Failure;
               }
            }
         """;

   private static string Source(string declarations, bool withPolyfill = true)
   {
      return _HEADER + declarations + _FOOTER + (withPolyfill ? CSharp15Polyfills.Source : "");
   }

   [Fact]
   public async Task Should_not_report_TTRESG054_when_nested_intermediate_is_closed_union_with_public_constructor()
   {
      await AnalyzerVerifier.VerifyAnalyzerAsync(Source(_UNION_WITH_NESTED_UNION), [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_report_TTRESG054_and_TTRESG009_when_nested_union_has_public_constructor_and_closed_types_are_not_supported()
   {
      var expected = new[]
                     {
                        AnalyzerVerifier.Diagnostic("TTRESG054").WithLocation(0).WithArguments("Failure"),
                        AnalyzerVerifier.Diagnostic("TTRESG009").WithLocation(1).WithArguments("Failure")
                     };

      await AnalyzerVerifier.VerifyAnalyzerAsync(Source(_UNION_WITH_NESTED_UNION, withPolyfill: false), [typeof(RegularUnionAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_report_TTRESG054_when_nested_union_has_no_case_and_has_public_constructor()
   {
      // Without a case the generator emits no part, so the nested union is not closed.
      var code = Source("""
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class First : TestUnion;

               [RegularUnion]
               public partial class {|#0:Failure|} : TestUnion
               {
                  public Failure() { }
               }
            }
         """);
      var expected = AnalyzerVerifier.Diagnostic("TTRESG054").WithLocation(0).WithArguments("Failure");

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_report_TTRESG055_when_nested_record_union_has_no_case()
   {
      // Without a case the generator emits no part, so the nested union is not closed.
      var code = Source("""
            [RegularUnion]
            public partial record TestUnion
            {
               public sealed record First : TestUnion;

               [RegularUnion]
               public partial record {|#0:Failure|} : TestUnion;
            }
         """);
      var expected = AnalyzerVerifier.Diagnostic("TTRESG055").WithLocation(0).WithArguments("Failure");

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_report_TTRESG054_when_nested_intermediate_has_no_attribute_and_is_not_closed()
   {
      var code = Source("""
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class First : TestUnion;

               public class {|#0:Failure|} : TestUnion
               {
                  public Failure() { }

                  public sealed class NotFound : Failure;
               }
            }
         """);
      var expected = AnalyzerVerifier.Diagnostic("TTRESG054").WithLocation(0).WithArguments("Failure");

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_report_TTRESG055_when_nested_record_intermediate_is_not_closed()
   {
      var code = Source("""
            [RegularUnion]
            public partial record TestUnion
            {
               public sealed record First : TestUnion;

               public record {|#0:Failure|} : TestUnion
               {
                  public sealed record NotFound : Failure;
               }
            }
         """);
      var expected = AnalyzerVerifier.Diagnostic("TTRESG055").WithLocation(0).WithArguments("Failure");

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }
}
