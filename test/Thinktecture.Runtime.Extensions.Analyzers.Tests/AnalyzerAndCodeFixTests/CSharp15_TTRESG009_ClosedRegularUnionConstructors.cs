using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using AnalyzerVerifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// A closed regular union allows every constructor accessibility and a primary constructor (no TTRESG009, no TTRESG043).
// ReSharper disable once InconsistentNaming
public class CSharp15_TTRESG009_ClosedRegularUnionConstructors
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

   private static string Source(string declarations, bool withPolyfill = true)
   {
      return _HEADER + declarations + _FOOTER + (withPolyfill ? CSharp15Polyfills.Source : "");
   }

   private static string UnionWithConstructor(string accessModifier)
   {
      return $$"""
                  [RegularUnion]
                  public partial class TestUnion
                  {
                     {{accessModifier}} {|#0:TestUnion|}() { }

                     public sealed class First : TestUnion;
                  }
               """;
   }

   [Theory]
   [InlineData("public")]
   [InlineData("protected")]
   [InlineData("internal")]
   public async Task Should_not_report_TTRESG009_when_closed_union_has_non_private_constructor(string accessModifier)
   {
      var code = Source(UnionWithConstructor(accessModifier).Replace("{|#0:TestUnion|}", "TestUnion"));

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_not_report_TTRESG043_when_closed_record_union_has_primary_constructor()
   {
      var code = Source("""
            [RegularUnion]
            public closed partial record Shape(string Name)
            {
               public sealed record Circle(string Name) : Shape(Name);
            }
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_not_report_TTRESG043_when_closed_class_union_has_primary_constructor()
   {
      var code = Source("""
            [RegularUnion]
            public partial class TestUnion(string name)
            {
               public string Name { get; } = name;

               public sealed class First() : TestUnion("first");
            }
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_report_TTRESG009_when_union_has_non_private_constructor_and_closed_types_are_not_supported()
   {
      var code = Source(UnionWithConstructor("public"), withPolyfill: false);
      var expected = AnalyzerVerifier.Diagnostic("TTRESG009").WithLocation(0).WithArguments("TestUnion");

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_report_TTRESG009_when_union_has_non_private_constructor_and_language_version_is_CSharp14()
   {
      var code = Source(UnionWithConstructor("public"));
      var expected = AnalyzerVerifier.Diagnostic("TTRESG009").WithLocation(0).WithArguments("TestUnion");

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], LanguageVersion.CSharp14, expected);
   }

   [Fact]
   public async Task Should_report_TTRESG043_when_union_has_primary_constructor_and_language_version_is_CSharp14()
   {
      var code = Source("""
            [RegularUnion]
            public partial class {|#0:TestUnion|}(string name)
            {
               public string Name { get; } = name;

               public sealed class First() : TestUnion("first");
            }
         """);
      var expected = AnalyzerVerifier.Diagnostic("TTRESG043").WithLocation(0).WithArguments("TestUnion");

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], LanguageVersion.CSharp14, expected);
   }

   [Fact]
   public async Task Should_report_TTRESG009_when_union_is_abstract()
   {
      var code = Source("""
            [RegularUnion]
            public {|#1:abstract|} partial class TestUnion
            {
               public {|#0:TestUnion|}() { }

               public sealed class First : TestUnion;
            }
         """);
      var expected = new[]
                     {
                        AnalyzerVerifier.Diagnostic("TTRESG009").WithLocation(0).WithArguments("TestUnion"),
                        AnalyzerVerifier.Diagnostic("TTRESG111").WithLocation(1).WithArguments("TestUnion")
                     };

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(RegularUnionAttribute).Assembly], expected);
   }
}
