using System;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Thinktecture.CodeAnalysis.Annotations;
using Thinktecture.CodeAnalysis.RegularUnions;
using Thinktecture.Runtime.Tests.Verifiers;
using AnalyzerVerifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsRegularUnionCoverageAnalyzer>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// The verifier runs only the coverage analyzer, so no other TTRESG id appears. The unions of these tests are closed.
// ReSharper disable once InconsistentNaming
public class CSharp15_TTRESG090_CaseNotCoveredByGeneratedCode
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
      return _HEADER + declarations + _FOOTER + CSharp15Polyfills.Source;
   }

   private static DiagnosticResult Expect(int location, string type, string union = "TestUnion")
   {
      return AnalyzerVerifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(location).WithArguments(type, union);
   }

   [Fact]
   public async Task Should_report_at_union_when_class_is_declared_only_by_another_source_generator()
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
   public async Task Should_not_report_when_closed_union_has_nested_and_outside_case()
   {
      var code = Source("""
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class First : TestUnion;
            }

            public sealed class Outside : TestUnion;
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], _generators);
   }

   [Fact]
   public async Task Should_report_only_case_that_is_missing_in_emitted_case_list()
   {
      // The explicit 'IMetadataOwner.Metadata' is written exactly as the source generator writes it.
      var code = Source("""
            [RegularUnion]
            public partial class TestUnion : global::Thinktecture.Internal.IMetadataOwner
            {
               static global::Thinktecture.Internal.Metadata global::Thinktecture.Internal.IMetadataOwner.Metadata { get; }
                  = new global::Thinktecture.Internal.Metadata.RegularUnion(typeof(global::TestNamespace.TestUnion))
                  {
                     TypeMembers = new global::System.Collections.Generic.List<global::System.Type>
                                   {
                                       typeof(global::TestNamespace.Listed)
                                   }
                                   .AsReadOnly()
                  };
            }

            public sealed class Listed : TestUnion;

            public sealed class {|#0:NotListed|} : TestUnion;
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], Expect(0, "NotListed"));
   }

   [Fact]
   public async Task Should_report_at_union_when_class_declared_only_by_another_source_generator_derives_from_closed_generic_union()
   {
      // 'ThinktectureRuntimeExtensionsAnalyzer' does not analyze generated code, so no TTRESG087 is reported for the class, and this analyzer reports it.
      var code = Source("""
            [RegularUnion]
            public partial class {|#0:TestUnion|}<T>
            {
               protected TestUnion() { }

               public sealed class First : TestUnion<T>;
            }
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code,
                                                 [typeof(RegularUnionAttribute).Assembly],
                                                 [.. _generators, typeof(GenericDerivedClassEmittingGenerator)],
                                                 Expect(0, "GeneratedCase", "TestUnion<T>"));
   }

   [Fact]
   public async Task Should_not_report_when_outside_class_derives_from_closed_generic_union()
   {
      // TTRESG087 of 'ThinktectureRuntimeExtensionsAnalyzer' reports the outside class.
      var code = Source("""
            [RegularUnion]
            public partial class TestUnion<T>
            {
               protected TestUnion() { }

               public sealed class First : TestUnion<T>;
            }

            public sealed class Outside : TestUnion<int>;
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], _generators);
   }
}
