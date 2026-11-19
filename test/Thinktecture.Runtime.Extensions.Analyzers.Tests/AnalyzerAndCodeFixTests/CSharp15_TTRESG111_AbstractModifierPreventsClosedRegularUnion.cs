using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using AnalyzerVerifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.CodeFixVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer, Thinktecture.CodeAnalysis.CodeFixes.ThinktectureRuntimeExtensionsCodeFixProvider>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// ReSharper disable once InconsistentNaming
public class CSharp15_TTRESG111_AbstractModifierPreventsClosedRegularUnion
{
   private const string _DIAGNOSTIC_ID = "TTRESG111";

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

   private static DiagnosticResult Expect(int location, string type)
   {
      return Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(location).WithArguments(type);
   }

   [Fact]
   public async Task Should_trigger_and_replace_abstract_when_class_union_is_abstract()
   {
      var code = Source("""
            [RegularUnion]
            public /* keep */ {|#0:abstract|} partial class TestUnion
            {
               private TestUnion() { }
               public sealed class First : TestUnion { public First() : base() { } }
            }
         """);
      var fixedCode = Source("""
            [RegularUnion]
            public /* keep */ closed partial class TestUnion
            {
               private TestUnion() { }
               public sealed class First : TestUnion { public First() : base() { } }
            }
         """);

      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(RegularUnionAttribute).Assembly], Expect(0, "TestUnion"));
   }

   [Fact]
   public async Task Should_replace_all_when_root_and_nested_union_and_second_declaration_are_abstract()
   {
      var code = Source("""
            [RegularUnion]
            public {|#0:abstract|} partial class TestUnion
            {
               private TestUnion() { }
               public sealed class First : TestUnion { public First() : base() { } }

               [RegularUnion]
               public {|#1:abstract|} partial class Nested : TestUnion
               {
                  private Nested() { }
                  public sealed class Second : Nested { public Second() : base() { } }
               }
            }

            public {|#2:abstract|} partial class TestUnion;
         """);
      var fixedCode = Source("""
            [RegularUnion]
            public closed partial class TestUnion
            {
               private TestUnion() { }
               public sealed class First : TestUnion { public First() : base() { } }

               [RegularUnion]
               public closed partial class Nested : TestUnion
               {
                  private Nested() { }
                  public sealed class Second : Nested { public Second() : base() { } }
               }
            }

            public closed partial class TestUnion;
         """);

      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(RegularUnionAttribute).Assembly], Expect(0, "TestUnion"), Expect(1, "Nested"), Expect(2, "TestUnion"));
   }

   [Fact]
   public async Task Should_trigger_and_replace_abstract_when_record_union_is_abstract()
   {
      var code = Source("""
            [RegularUnion]
            public {|#0:abstract|} partial record TestUnion
            {
               private TestUnion() { }
               public sealed record First : TestUnion { public First() : base() { } }
            }
         """);
      var fixedCode = Source("""
            [RegularUnion]
            public closed partial record TestUnion
            {
               private TestUnion() { }
               public sealed record First : TestUnion { public First() : base() { } }
            }
         """);

      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(RegularUnionAttribute).Assembly], Expect(0, "TestUnion"));
   }

   [Fact]
   public async Task Should_trigger_and_replace_abstract_when_generic_union_is_abstract()
   {
      var code = Source("""
            [RegularUnion]
            public {|#0:abstract|} partial class TestUnion<T>
            {
               private TestUnion() { }
               public sealed class First : TestUnion<T> { public First() : base() { } }
            }
         """);
      var fixedCode = Source("""
            [RegularUnion]
            public closed partial class TestUnion<T>
            {
               private TestUnion() { }
               public sealed class First : TestUnion<T> { public First() : base() { } }
            }
         """);

      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(RegularUnionAttribute).Assembly], Expect(0, "TestUnion<T>"));
   }

   [Fact]
   public async Task Should_trigger_and_replace_abstract_when_nested_union_is_abstract()
   {
      var code = Source("""
            [RegularUnion]
            public partial class TestUnion
            {
               private TestUnion() { }
               public sealed class First : TestUnion { public First() : base() { } }

               [RegularUnion]
               public {|#0:abstract|} partial class Nested : TestUnion
               {
                  private Nested() { }
                  public sealed class Second : Nested { public Second() : base() { } }
               }
            }
         """);
      var fixedCode = Source("""
            [RegularUnion]
            public partial class TestUnion
            {
               private TestUnion() { }
               public sealed class First : TestUnion { public First() : base() { } }

               [RegularUnion]
               public closed partial class Nested : TestUnion
               {
                  private Nested() { }
                  public sealed class Second : Nested { public Second() : base() { } }
               }
            }
         """);

      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(RegularUnionAttribute).Assembly], Expect(0, "Nested"));
   }

   [Fact]
   public async Task Should_trigger_when_union_has_UnionAttribute()
   {
      var code = Source("""
            [{|#1:Union|}]
            public {|#0:abstract|} partial class TestUnion
            {
               private TestUnion() { }
               public sealed class First : TestUnion { public First() : base() { } }
            }
         """);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code,
                                                 [typeof(RegularUnionAttribute).Assembly],
                                                 AnalyzerVerifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion"),
                                                 AnalyzerVerifier.Diagnostic("TTRESG1002").WithLocation(1).WithArguments("TestUnion", "UnionAttribute", "RegularUnionAttribute"));
   }

   [Fact]
   public async Task Should_not_trigger_when_union_is_declared_closed()
   {
      await AnalyzerVerifier.VerifyAnalyzerAsync(Source("""
            [RegularUnion]
            public closed partial class TestUnion
            {
               private TestUnion() { }
               public sealed class First : TestUnion { public First() : base() { } }
            }
         """), [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_not_trigger_when_union_has_no_modifier()
   {
      await AnalyzerVerifier.VerifyAnalyzerAsync(Source("""
            [RegularUnion]
            public partial class TestUnion
            {
               private TestUnion() { }
               public sealed class First : TestUnion { public First() : base() { } }
            }
         """), [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_not_trigger_when_intermediate_without_attribute_is_abstract()
   {
      await AnalyzerVerifier.VerifyAnalyzerAsync(Source("""
            [RegularUnion]
            public partial class TestUnion
            {
               private TestUnion() { }

               public abstract class Mid : TestUnion
               {
                  private Mid() { }
                  public sealed class Leaf : Mid { public Leaf() : base() { } }
               }
            }
         """), [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_not_trigger_when_smart_enum_with_derived_types_is_abstract()
   {
      await AnalyzerVerifier.VerifyAnalyzerAsync(Source("""
            [SmartEnum<int>]
            public abstract partial class TestEnum
            {
               public static readonly TestEnum Item1 = default!;

               private sealed class Derived : TestEnum;
            }
         """), [typeof(RegularUnionAttribute).Assembly]);
   }

   private const string _ABSTRACT_UNION = """
         [RegularUnion]
         public abstract partial class TestUnion
         {
            private TestUnion() { }
            public sealed class First : TestUnion { public First() : base() { } }
         }
      """;

   [Fact]
   public async Task Should_not_trigger_when_IsClosedTypeAttribute_is_missing()
   {
      await AnalyzerVerifier.VerifyAnalyzerAsync(Source(_ABSTRACT_UNION, withPolyfill: false), [typeof(RegularUnionAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_not_trigger_when_language_version_is_csharp_14()
   {
      await AnalyzerVerifier.VerifyAnalyzerAsync(Source(_ABSTRACT_UNION), [typeof(RegularUnionAttribute).Assembly], LanguageVersion.CSharp14);
   }

   [Fact]
   public async Task Should_not_trigger_when_union_has_no_derived_inner_types()
   {
      await AnalyzerVerifier.VerifyAnalyzerAsync(Source("""
            [RegularUnion]
            public abstract partial class TestUnion
            {
               private TestUnion() { }
            }
         """), [typeof(RegularUnionAttribute).Assembly]);
   }
}
