using System;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Thinktecture.CodeAnalysis.Annotations;
using Thinktecture.CodeAnalysis.RegularUnions;
using Thinktecture.Runtime.Tests.TestRegularUnions;
using Thinktecture.Runtime.Tests.Verifiers;
using AnalyzerVerifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsRegularUnionCoverageAnalyzer>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// The verifier runs only the coverage analyzer, so no other TTRESG id appears. The unions of these tests are not closed.
// ReSharper disable once InconsistentNaming
public class TTRESG090_CaseNotCoveredByGeneratedCode
{
   private const string _DIAGNOSTIC_ID = "TTRESG090";

   private static readonly Type[] _generators = [typeof(RegularUnionSourceGenerator), typeof(AnnotationsSourceGenerator)];

   private const string _HEADER = """

      using System;
      using Thinktecture;

      namespace TestNamespace
      {

      """;

   private const string _FOOTER = """

      }
      """;

   private static string Source(string declarations)
   {
      return _HEADER + declarations + _FOOTER;
   }

   private static DiagnosticResult Expect(int location, string type, string union = "TestUnion")
   {
      return AnalyzerVerifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(location).WithArguments(type, union);
   }

   [Fact]
   public async Task Should_report_at_union_when_class_is_declared_only_by_another_source_generator_and_union_is_not_closed()
   {
      var code = Source("""
            [RegularUnion]
            public partial class {|#0:TestUnion|}
            {
               protected TestUnion() { }

               public sealed class First : TestUnion;
            }
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code,
                                                 [typeof(RegularUnionAttribute).Assembly],
                                                 [.. _generators, typeof(DerivedClassEmittingGenerator)],
                                                 Expect(0, "GeneratedCase"));
   }

   [Fact]
   public async Task Should_report_at_class_when_class_is_declared_in_user_code()
   {
      var code = Source("""
            [RegularUnion]
            public partial record TestUnion
            {
               public sealed record First : TestUnion;
            }

            public sealed record {|#0:Outside|} : TestUnion
            {
               public Outside(TestUnion other) : base(other) { }
            }
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], _generators, Expect(0, "Outside"));
   }

   [Fact]
   public async Task Should_report_at_class_when_class_is_declared_in_user_code_and_switch_and_map_are_not_generated()
   {
      var code = Source("""
            [RegularUnion(SwitchMethods = SwitchMapMethodsGeneration.None, MapMethods = SwitchMapMethodsGeneration.None)]
            public partial record TestUnion
            {
               public sealed record First : TestUnion;
            }

            public sealed record {|#0:Outside|} : TestUnion
            {
               public Outside(TestUnion other) : base(other) { }
            }
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], _generators, Expect(0, "Outside"));
   }

   [Fact]
   public async Task Should_report_once_at_class_when_class_has_user_and_generated_declarations()
   {
      // Without the protected constructor the outside class gets CS0122.
      var code = Source("""
            [RegularUnion]
            public partial class TestUnion
            {
               protected TestUnion() { }

               public sealed class First : TestUnion;
            }

            public sealed partial class {|#0:GeneratedCase|} : TestUnion;
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code,
                                                 [typeof(RegularUnionAttribute).Assembly],
                                                 [.. _generators, typeof(PartialClassEmittingGenerator)],
                                                 Expect(0, "GeneratedCase"));
   }

   [Fact]
   public async Task Should_report_at_class_when_union_has_only_outside_class_and_no_generated_part()
   {
      var code = Source("""
            [RegularUnion]
            public partial class TestUnion
            {
               protected TestUnion() { }
            }

            public sealed class {|#0:Outside|} : TestUnion;
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], Expect(0, "Outside"));
   }

   [Fact]
   public async Task Should_not_report_when_cases_are_nested_and_union_has_no_generated_part()
   {
      var code = Source("""
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class First : TestUnion;

               public sealed class Second : TestUnion;
            }
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_not_report_when_outside_class_is_abstract()
   {
      var code = Source("""
            [RegularUnion]
            public partial class TestUnion
            {
               protected TestUnion() { }

               public sealed class First : TestUnion;
            }

            public abstract class Outside : TestUnion;
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_not_report_when_union_is_declared_in_referenced_assembly()
   {
      var code = Source("""
            public sealed record Derived : Thinktecture.Runtime.Tests.TestRegularUnions.TestUnionRecord
            {
               public Derived(Thinktecture.Runtime.Tests.TestRegularUnions.TestUnionRecord other) : base(other) { }
            }
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly, typeof(TestUnionRecord).Assembly]);
   }
}
