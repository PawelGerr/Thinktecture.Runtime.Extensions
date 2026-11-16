using System.Threading.Tasks;
using AnalyzerVerifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.CodeFixVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer, Thinktecture.CodeAnalysis.CodeFixes.ThinktectureRuntimeExtensionsCodeFixProvider>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// The sources of this class use the non-generic UnionAttribute on purpose.
// ReSharper disable InconsistentNaming
public class TTRESG1002_UseRegularUnionAttribute
{
   private const string _DIAGNOSTIC_ID = "TTRESG1002";

   private static string CreateSource(string usings, string attribute, string @namespace = "TestNamespace")
   {
      return $$"""
         {{usings}}

         namespace {{@namespace}}
         {
            [{{attribute}}]
            public partial class TestUnion
            {
               public sealed class First : TestUnion;
            }
         }
         """;
   }

   [Theory]
   [InlineData("using Thinktecture;", "Union", "RegularUnion")]
   [InlineData("using Thinktecture;", "UnionAttribute", "RegularUnionAttribute")]
   [InlineData("", "Thinktecture.Union", "Thinktecture.RegularUnion")]
   [InlineData("", "Thinktecture.UnionAttribute", "Thinktecture.RegularUnionAttribute")]
   [InlineData("", "global::Thinktecture.Union", "global::Thinktecture.RegularUnion")]
   [InlineData("using TT = Thinktecture;", "TT.Union", "TT.RegularUnion")]
   [InlineData("using TT = Thinktecture;", "TT::Union", "TT::RegularUnion")]
   public async Task Should_replace_attribute_name_and_keep_qualifier(string usings, string name, string fixedName)
   {
      var code = CreateSource(usings, $"{{|#0:{name}|}}");
      var fixedCode = CreateSource(usings, fixedName);

      var expected = Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute", "RegularUnionAttribute");
      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(ComplexValueObjectAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_keep_attribute_arguments()
   {
      const string arguments = "(SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads, SwitchMapStateParameterName = \"ctx\")";
      var code = CreateSource("using Thinktecture;", $"{{|#0:Union|}}{arguments}");
      var fixedCode = CreateSource("using Thinktecture;", $"RegularUnion{arguments}");

      var expected = Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute", "RegularUnionAttribute");
      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(ComplexValueObjectAttribute).Assembly], expected);
   }

   [Theory]
   [InlineData("using U = Thinktecture.UnionAttribute;", "U", "Thinktecture.RegularUnion")]
   [InlineData("using UnionAttribute = Thinktecture.UnionAttribute;", "Union", "Thinktecture.RegularUnion")]
   // The simplifier removes the suffix 'Attribute' from a name that the code fix had to qualify.
   [InlineData("using UnionAttribute = Thinktecture.UnionAttribute;", "UnionAttribute", "Thinktecture.RegularUnion")]
   [InlineData("using Thinktecture; using UnionAttribute = Thinktecture.UnionAttribute;", "Union", "RegularUnion")]
   public async Task Should_qualify_new_name_when_UnionAttribute_is_used_through_alias_only(string usings, string name, string fixedName)
   {
      var code = CreateSource(usings, $"{{|#0:{name}|}}");
      var fixedCode = CreateSource(usings, fixedName);

      var expected = Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute", "RegularUnionAttribute");
      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(ComplexValueObjectAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_use_global_alias_when_namespace_Thinktecture_is_hidden_by_other_namespace()
   {
      const string usings = "using U = Thinktecture.UnionAttribute;";
      var code = CreateSource(usings, "{|#0:U|}", "Company.Thinktecture.Api");
      var fixedCode = CreateSource(usings, "global::Thinktecture.RegularUnion", "Company.Thinktecture.Api");

      var expected = Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute", "RegularUnionAttribute");
      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(ComplexValueObjectAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_qualify_new_name_when_another_RegularUnionAttribute_is_in_scope()
   {
      static string CreateSourceWithOtherAttribute(string attribute)
      {
         return $$"""
            using Thinktecture;
            using Other;

            namespace Other
            {
               public sealed class RegularUnionAttribute : System.Attribute;
            }

            namespace TestNamespace
            {
               [{{attribute}}]
               public partial class TestUnion
               {
                  public sealed class First : TestUnion;
               }
            }
            """;
      }

      var code = CreateSourceWithOtherAttribute("{|#0:Union|}");
      var fixedCode = CreateSourceWithOtherAttribute("Thinktecture.RegularUnion");

      var expected = Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute", "RegularUnionAttribute");
      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(ComplexValueObjectAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_fix_all_occurrences_in_document()
   {
      var code = """
         using System;
         using Thinktecture;

         namespace TestNamespace
         {
            [{|#0:Union|}, Serializable]
            public partial class TestUnion
            {
               public sealed class First : TestUnion;

               [/* before */ {|#1:Union|} /* after */ (SwitchMethods = SwitchMapMethodsGeneration.None)]
               public abstract partial class Second : TestUnion
               {
                  private Second()
                  {
                  }

                  public sealed class Third : Second;
               }
            }

            [{|#2:Union|}]
            public partial record TestRecord
            {
               public sealed record First : TestRecord;
            }

            [AdHocUnion<string, int>]
            public partial class TestAdHocUnion;
         }
         """;

      var fixedCode = """
         using System;
         using Thinktecture;

         namespace TestNamespace
         {
            [RegularUnion, Serializable]
            public partial class TestUnion
            {
               public sealed class First : TestUnion;

               [/* before */ RegularUnion /* after */ (SwitchMethods = SwitchMapMethodsGeneration.None)]
               public abstract partial class Second : TestUnion
               {
                  private Second()
                  {
                  }

                  public sealed class Third : Second;
               }
            }

            [RegularUnion]
            public partial record TestRecord
            {
               public sealed record First : TestRecord;
            }

            [AdHocUnion<string, int>]
            public partial class TestAdHocUnion;
         }
         """;

      await Verifier.VerifyCodeFixAsync(code,
                                        fixedCode,
                                        [typeof(ComplexValueObjectAttribute).Assembly],
                                        Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute", "RegularUnionAttribute"),
                                        Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(1).WithArguments("Second", "UnionAttribute", "RegularUnionAttribute"),
                                        Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(2).WithArguments("TestRecord", "UnionAttribute", "RegularUnionAttribute"));
   }

   [Fact]
   public async Task Should_still_apply_regular_union_rules_when_type_has_UnionAttribute()
   {
      var code = """
         using Thinktecture;

         namespace TestNamespace
         {
            [{|#0:Union|}]
            public partial record TestUnion
            {
               public record {|#1:First|} : TestUnion;
            }
         }
         """;

      await AnalyzerVerifier.VerifyAnalyzerAsync(code,
                                                 [typeof(ComplexValueObjectAttribute).Assembly],
                                                 AnalyzerVerifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute", "RegularUnionAttribute"),
                                                 AnalyzerVerifier.Diagnostic("TTRESG055").WithLocation(1).WithArguments("First"));
   }

   [Fact]
   public async Task Should_not_trigger_when_type_has_RegularUnionAttribute_or_AdHocUnionAttribute()
   {
      var code = """
         using Thinktecture;

         namespace TestNamespace
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class First : TestUnion;
            }

            [AdHocUnion<string, int>]
            public partial class TestAdHocUnion;

            [AdHocUnion(typeof(string), typeof(int))]
            public partial class TestNonGenericAdHocUnion;
         }
         """;

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(ComplexValueObjectAttribute).Assembly]);
   }

   [Theory]
   [InlineData("Union, RegularUnion")]
   [InlineData("RegularUnion, Union")]
   public async Task Should_not_trigger_when_type_has_both_regular_union_attributes(string attributes)
   {
      // The source generator reports TTRESG066 for this type. A fix would produce a duplicate attribute (CS0579).
      var code = CreateSource("using Thinktecture;", attributes);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(ComplexValueObjectAttribute).Assembly]);
   }
}
