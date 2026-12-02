using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using AnalyzerVerifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// The rules TTRESG053 to TTRESG056 apply to a case of a closed regular union that is declared outside the union type.
// The analyzer under test never reports TTRESG090, so the tests run without the source generators.
// ReSharper disable once InconsistentNaming
public class CSharp15_OutsideCasesOfClosedRegularUnion
{
   private const string _HEADER = """

      using System;
      using Thinktecture;

      """;

   private const string _CLASS_UNION = """
         [RegularUnion]
         public partial class TestUnion
         {
            public sealed class First : TestUnion;
         }
      """;

   private const string _RECORD_UNION = """
         [RegularUnion]
         public partial record TestUnion
         {
            public sealed record First : TestUnion;
         }
      """;

   private static string Source(string declarations)
   {
      return _HEADER + declarations + CSharp15Polyfills.Source;
   }

   private static string InTestNamespace(string declarations)
   {
      return Source($$"""
                      namespace TestNamespace
                      {
                      {{declarations}}
                      }
                      """);
   }

   private static Task VerifyAsync(string code, params DiagnosticResult[] expected)
   {
      return AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_not_report_when_sealed_outside_case_is_in_another_namespace()
   {
      var code = Source($$"""
                          namespace TestNamespace
                          {
                          {{_CLASS_UNION}}
                          }

                          namespace OtherNamespace
                          {
                             public sealed class Outside : TestNamespace.TestUnion;
                          }
                          """);

      await VerifyAsync(code);
   }

   [Fact]
   public async Task Should_not_report_when_sealed_outside_case_is_nested_in_unrelated_type()
   {
      var code = InTestNamespace(_CLASS_UNION + """

            public static class Errors
            {
               public sealed class NotFound : TestUnion;
            }
         """);

      await VerifyAsync(code);
   }

   [Fact]
   public async Task Should_report_TTRESG053_when_outside_case_is_generic()
   {
      var code = InTestNamespace(_CLASS_UNION + """

            public sealed class {|#0:Outside|}<T> : TestUnion;
         """);

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG053").WithLocation(0).WithArguments("Outside<T>"));
   }

   [Fact]
   public async Task Should_report_TTRESG053_when_outside_case_is_nested_in_generic_type()
   {
      var code = InTestNamespace(_CLASS_UNION + """

            public static class Container<T>
            {
               public sealed class {|#0:Outside|} : TestUnion;
            }
         """);

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG053").WithLocation(0).WithArguments("Outside"));
   }

   [Fact]
   public async Task Should_report_TTRESG054_when_outside_class_is_not_sealed_and_has_public_constructor()
   {
      var code = InTestNamespace(_CLASS_UNION + """

            public class {|#0:Outside|} : TestUnion
            {
               public Outside() { }
            }
         """);

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG054").WithLocation(0).WithArguments("Outside"));
   }

   [Fact]
   public async Task Should_report_TTRESG055_when_outside_record_is_not_sealed()
   {
      var code = InTestNamespace(_RECORD_UNION + """

            public record {|#0:Outside|} : TestUnion;
         """);

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG055").WithLocation(0).WithArguments("Outside"));
   }

   [Fact]
   public async Task Should_report_TTRESG054_when_outside_union_has_no_case()
   {
      // Without a case the generator emits no part, so the outside union is not closed and keeps its implicit public constructor.
      var code = InTestNamespace(_CLASS_UNION + """

            [RegularUnion]
            public partial class {|#0:Failure|} : TestUnion;
         """);

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG054").WithLocation(0).WithArguments("Failure"));
   }

   [Fact]
   public async Task Should_not_report_when_outside_class_is_closed_and_has_public_constructor()
   {
      var code = InTestNamespace(_CLASS_UNION + """

            public closed class Outside : TestUnion
            {
               public Outside() { }
            }
         """);

      await VerifyAsync(code);
   }

   [Fact]
   public async Task Should_report_TTRESG056_when_outside_case_is_internal_and_union_is_public()
   {
      var code = InTestNamespace(_CLASS_UNION + """

            internal sealed class {|#0:Outside|} : TestUnion;
         """);

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG056").WithLocation(0).WithArguments("Outside", "TestUnion"));
   }

   [Fact]
   public async Task Should_report_TTRESG056_when_outside_case_is_nested_in_less_accessible_type()
   {
      var code = InTestNamespace(_CLASS_UNION + """

            internal static class Errors
            {
               public sealed class {|#0:NotFound|} : TestUnion;
            }
         """);

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG056").WithLocation(0).WithArguments("NotFound", "TestUnion"));
   }

   [Fact]
   public async Task Should_not_report_TTRESG056_when_internal_case_derives_from_public_union_in_internal_type()
   {
      var code = InTestNamespace("""
            internal static class Container
            {
               [RegularUnion]
               public partial class TestUnion
               {
                  public sealed class First : TestUnion;
               }
            }

            internal sealed class Outside : Container.TestUnion;
         """);

      await VerifyAsync(code);
   }

   [Fact]
   public async Task Should_not_report_TTRESG056_when_outside_intermediate_is_abstract_and_has_private_constructors()
   {
      var code = InTestNamespace(_CLASS_UNION + """

            internal abstract class Outside : TestUnion
            {
               private Outside() { }
            }
         """);

      await VerifyAsync(code);
   }

   [Fact]
   public async Task Should_report_each_rule_once_when_class_has_two_unions_in_base_chain()
   {
      var code = InTestNamespace("""
            [RegularUnion]
            public partial class Result
            {
               public sealed class Success : Result;

               [RegularUnion]
               public partial class Failure : Result
               {
                  public sealed class NotFound : Failure;
               }
            }

            public class {|#0:Outside|} : Result.Failure
            {
               public Outside() { }
            }
         """);

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG054").WithLocation(0).WithArguments("Outside"));
   }

   // Layout (a): an outside union 'Failure' with a nested class. The nested path of 'Failure' reports, the path of 'Result' stays silent.
   private static string NestedInOutsideUnion(string unionKeyword, string nestedCase)
   {
      return InTestNamespace($$"""
                                  [RegularUnion]
                                  public partial {{unionKeyword}} Result
                                  {
                                     public sealed {{unionKeyword}} Success : Result;
                                  }

                                  [RegularUnion]
                                  public partial {{unionKeyword}} Failure : Result
                                  {
                                     {{nestedCase}}
                                  }
                               """);
   }

   // Layout (b): a nested union 'Failure' and a nested sibling that derives from it. The nested path of 'Result' reports, the path of 'Failure' stays silent.
   private static string SiblingOfNestedUnion(string unionKeyword, string sibling)
   {
      return InTestNamespace($$"""
                                  [RegularUnion]
                                  public partial {{unionKeyword}} Result
                                  {
                                     public sealed {{unionKeyword}} Success : Result;

                                     [RegularUnion]
                                     public partial {{unionKeyword}} Failure : Result
                                     {
                                        public sealed {{unionKeyword}} Unauthorized : Failure;
                                     }

                                     {{sibling}}
                                  }
                               """);
   }

   [Fact]
   public async Task Should_report_TTRESG054_once_when_class_is_nested_in_outside_union()
   {
      var code = NestedInOutsideUnion("class", "public class {|#0:X|} : Failure { public X() { } }");

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG054").WithLocation(0).WithArguments("X"));
   }

   [Fact]
   public async Task Should_report_TTRESG054_once_when_sibling_derives_from_nested_union()
   {
      var code = SiblingOfNestedUnion("class", "public class {|#0:NotFound|} : Failure { public NotFound() { } }");

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG054").WithLocation(0).WithArguments("NotFound"));
   }

   [Fact]
   public async Task Should_report_TTRESG053_once_when_class_is_nested_in_outside_union()
   {
      var code = NestedInOutsideUnion("class", "public sealed class {|#0:X|}<T> : Failure;");

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG053").WithLocation(0).WithArguments("X<T>"));
   }

   [Fact]
   public async Task Should_report_TTRESG053_once_when_sibling_derives_from_nested_union()
   {
      var code = SiblingOfNestedUnion("class", "public sealed class {|#0:NotFound|}<T> : Failure;");

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG053").WithLocation(0).WithArguments("NotFound<T>"));
   }

   [Fact]
   public async Task Should_report_TTRESG055_once_when_record_is_nested_in_outside_union()
   {
      var code = NestedInOutsideUnion("record", "public record {|#0:X|} : Failure;");

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG055").WithLocation(0).WithArguments("X"));
   }

   [Fact]
   public async Task Should_report_TTRESG055_once_when_sibling_record_derives_from_nested_union()
   {
      var code = SiblingOfNestedUnion("record", "public record {|#0:NotFound|} : Failure;");

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG055").WithLocation(0).WithArguments("NotFound"));
   }

   [Fact]
   public async Task Should_report_TTRESG056_once_when_class_is_nested_in_outside_union()
   {
      var code = NestedInOutsideUnion("class", "internal sealed class {|#0:X|} : Failure;");

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG056").WithLocation(0).WithArguments("X", "Failure"));
   }

   [Fact]
   public async Task Should_report_TTRESG056_once_when_sibling_derives_from_nested_union()
   {
      var code = SiblingOfNestedUnion("class", "internal sealed class {|#0:NotFound|} : Failure;");

      await VerifyAsync(code, AnalyzerVerifier.Diagnostic("TTRESG056").WithLocation(0).WithArguments("NotFound", "Result"));
   }
}
