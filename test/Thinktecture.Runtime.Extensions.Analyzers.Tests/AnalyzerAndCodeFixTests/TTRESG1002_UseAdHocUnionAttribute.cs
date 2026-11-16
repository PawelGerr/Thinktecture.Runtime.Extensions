using System.Threading.Tasks;
using AnalyzerVerifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.CodeFixVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer, Thinktecture.CodeAnalysis.CodeFixes.ThinktectureRuntimeExtensionsCodeFixProvider>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// The sources of this class use the generic UnionAttribute on purpose.
// ReSharper disable InconsistentNaming
public class TTRESG1002_UseAdHocUnionAttribute
{
   private const string _DIAGNOSTIC_ID = "TTRESG1002";

   private static string CreateSource(string usings, string attribute, string @namespace = "TestNamespace", string declaration = "public partial class TestUnion;")
   {
      return $$"""
         {{usings}}

         namespace {{@namespace}}
         {
            [{{attribute}}]
            {{declaration}}
         }
         """;
   }

   [Theory]
   [InlineData("using Thinktecture;", "Union<string, int>", "AdHocUnion<string, int>")]
   [InlineData("using Thinktecture;", "Union<string, int, bool>", "AdHocUnion<string, int, bool>")]
   [InlineData("using Thinktecture;", "Union<string, int, bool, System.Guid>", "AdHocUnion<string, int, bool, System.Guid>")]
   [InlineData("using Thinktecture;", "Union<string, int, bool, System.Guid, char>", "AdHocUnion<string, int, bool, System.Guid, char>")]
   [InlineData("using Thinktecture;", "Union<System.Collections.Generic.List<int>, System.Collections.Generic.Dictionary<string, int[]>>", "AdHocUnion<System.Collections.Generic.List<int>, System.Collections.Generic.Dictionary<string, int[]>>")]
   [InlineData("using Thinktecture;", "UnionAttribute<string, int>", "AdHocUnionAttribute<string, int>")]
   [InlineData("", "Thinktecture.Union<string, int>", "Thinktecture.AdHocUnion<string, int>")]
   [InlineData("", "Thinktecture.UnionAttribute<string, int>", "Thinktecture.AdHocUnionAttribute<string, int>")]
   [InlineData("", "global::Thinktecture.Union<string, int>", "global::Thinktecture.AdHocUnion<string, int>")]
   [InlineData("using TT = Thinktecture;", "TT.Union<string, int>", "TT.AdHocUnion<string, int>")]
   [InlineData("using TT = Thinktecture;", "TT::Union<string, int>", "TT::AdHocUnion<string, int>")]
   public async Task Should_replace_attribute_name_and_keep_qualifier_and_type_arguments(string usings, string name, string fixedName)
   {
      var code = CreateSource(usings, $"{{|#0:{name}|}}");
      var fixedCode = CreateSource(usings, fixedName);

      var expected = Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute<...>", "AdHocUnionAttribute<...>");
      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(ComplexValueObjectAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_keep_attribute_arguments()
   {
      const string arguments = "(T1Name = \"Text\", T2IsStateless = true, SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads, SwitchMapStateParameterName = \"ctx\")";
      var code = CreateSource("using Thinktecture;", $"{{|#0:Union<string, int>|}}{arguments}");
      var fixedCode = CreateSource("using Thinktecture;", $"AdHocUnion<string, int>{arguments}");

      var expected = Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute<...>", "AdHocUnionAttribute<...>");
      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(ComplexValueObjectAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_replace_attribute_name_of_generic_union()
   {
      const string declaration = "public partial struct TestUnion<T> where T : notnull;";
      var code = CreateSource("using Thinktecture;", "{|#0:Union<TypeParamRef1, string>|}", declaration: declaration);
      var fixedCode = CreateSource("using Thinktecture;", "AdHocUnion<TypeParamRef1, string>", declaration: declaration);

      var expected = Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion<T>", "UnionAttribute<...>", "AdHocUnionAttribute<...>");
      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(ComplexValueObjectAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_keep_short_name_when_namespace_Thinktecture_is_hidden_and_new_attribute_is_in_scope()
   {
      // Inside 'Company.Thinktecture.Api' the name 'Thinktecture' binds to 'Company.Thinktecture'.
      // The new attribute is in scope through the using directive of the compilation unit, so the short name is kept.
      var code = CreateSource("using Thinktecture;", "{|#0:Union<string, int>|}", "Company.Thinktecture.Api");
      var fixedCode = CreateSource("using Thinktecture;", "AdHocUnion<string, int>", "Company.Thinktecture.Api");

      var expected = Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute<...>", "AdHocUnionAttribute<...>");
      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(ComplexValueObjectAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_use_global_alias_when_new_name_must_be_qualified_and_namespace_Thinktecture_is_hidden()
   {
      static string CreateSourceWithOtherAttribute(string attribute)
      {
         return $$"""
            using Thinktecture;
            using Other;

            namespace Other
            {
               public sealed class AdHocUnionAttribute<T1, T2> : System.Attribute;
            }

            namespace Company.Thinktecture.Api
            {
               [{{attribute}}]
               public partial class TestUnion;
            }
            """;
      }

      var code = CreateSourceWithOtherAttribute("{|#0:Union<string, int>|}");
      var fixedCode = CreateSourceWithOtherAttribute("global::Thinktecture.AdHocUnion<string, int>");

      var expected = Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute<...>", "AdHocUnionAttribute<...>");
      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(ComplexValueObjectAttribute).Assembly], expected);
   }

   [Theory]
   [InlineData("public sealed class AdHocUnionAttribute<T1, T2> : System.Attribute;", "Thinktecture.AdHocUnion<string, int>")]
   [InlineData("public sealed class AdHocUnionAttribute<T1> : System.Attribute;", "AdHocUnion<string, int>")]
   [InlineData("public sealed class AdHocUnionAttribute : System.Attribute;", "AdHocUnion<string, int>")]
   public async Task Should_qualify_new_name_only_when_another_AdHocUnionAttribute_with_same_arity_is_in_scope(string otherAttribute, string fixedName)
   {
      string CreateSourceWithOtherAttribute(string attribute)
      {
         return $$"""
            using Thinktecture;
            using Other;

            namespace Other
            {
               {{otherAttribute}}
            }

            namespace TestNamespace
            {
               [{{attribute}}]
               public partial class TestUnion;
            }
            """;
      }

      var code = CreateSourceWithOtherAttribute("{|#0:Union<string, int>|}");
      var fixedCode = CreateSourceWithOtherAttribute(fixedName);

      var expected = Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute<...>", "AdHocUnionAttribute<...>");
      await Verifier.VerifyCodeFixAsync(code, fixedCode, [typeof(ComplexValueObjectAttribute).Assembly], expected);
   }

   [Fact]
   public async Task Should_fix_all_occurrences_of_regular_and_ad_hoc_unions_in_document()
   {
      var code = """
         using System;
         using Thinktecture;

         namespace TestNamespace
         {
            [{|#0:Union<string, int>|}, Serializable]
            public partial class TestUnion;

            [/* before */ {|#1:Union<string, int, bool>|} /* after */ (T1Name = "Text",
                                                              T2Name = "Number")]
            public partial struct TestStruct;

            [{|#2:Union|}]
            public partial class TestRegularUnion
            {
               public sealed class First : TestRegularUnion;
            }

            [AdHocUnion<string, int>]
            public partial class TestAdHocUnion;

            [AdHocUnion(typeof(string), typeof(int))]
            public partial class TestNonGenericAdHocUnion;
         }
         """;

      var fixedCode = """
         using System;
         using Thinktecture;

         namespace TestNamespace
         {
            [AdHocUnion<string, int>, Serializable]
            public partial class TestUnion;

            [/* before */ AdHocUnion<string, int, bool> /* after */ (T1Name = "Text",
                                                              T2Name = "Number")]
            public partial struct TestStruct;

            [RegularUnion]
            public partial class TestRegularUnion
            {
               public sealed class First : TestRegularUnion;
            }

            [AdHocUnion<string, int>]
            public partial class TestAdHocUnion;

            [AdHocUnion(typeof(string), typeof(int))]
            public partial class TestNonGenericAdHocUnion;
         }
         """;

      await Verifier.VerifyCodeFixAsync(code,
                                        fixedCode,
                                        [typeof(ComplexValueObjectAttribute).Assembly],
                                        Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute<...>", "AdHocUnionAttribute<...>"),
                                        Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(1).WithArguments("TestStruct", "UnionAttribute<...>", "AdHocUnionAttribute<...>"),
                                        Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(2).WithArguments("TestRegularUnion", "UnionAttribute", "RegularUnionAttribute"));
   }

   [Fact]
   public async Task Should_still_apply_ad_hoc_union_rules_when_type_has_generic_UnionAttribute()
   {
      var code = """
         using Thinktecture;

         namespace TestNamespace
         {
            [{|#0:Union<string, int>|}(SingleBackingFieldType = typeof(object), UseSingleBackingField = false)]
            public partial class TestUnion;
         }
         """;

      await AnalyzerVerifier.VerifyAnalyzerAsync(code,
                                                 [typeof(ComplexValueObjectAttribute).Assembly],
                                                 AnalyzerVerifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments("TestUnion", "UnionAttribute<...>", "AdHocUnionAttribute<...>"),
                                                 AnalyzerVerifier.Diagnostic("TTRESG075").WithSpan(5, 5, 5, 95).WithArguments("TestUnion"));
   }

   [Fact]
   public async Task Should_not_trigger_when_type_has_AdHocUnionAttribute()
   {
      var code = """
         using Thinktecture;

         namespace TestNamespace
         {
            [AdHocUnion<string, int>]
            public partial class TestUnion2;

            [AdHocUnion<string, int, bool>]
            public partial class TestUnion3;

            [AdHocUnion<string, int, bool, System.Guid>]
            public partial class TestUnion4;

            [AdHocUnion<string, int, bool, System.Guid, char>]
            public partial class TestUnion5;

            [AdHocUnion(typeof(string), typeof(int))]
            public partial class TestNonGenericAdHocUnion;
         }
         """;

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(ComplexValueObjectAttribute).Assembly]);
   }

   [Theory]
   [InlineData("Union<string, int>, AdHocUnion<string, int>")]
   [InlineData("AdHocUnion<string, int>, Union<string, int>")]
   [InlineData("Union<string, int>, AdHocUnion(typeof(string), typeof(int))")]
   public async Task Should_not_trigger_when_type_has_generic_UnionAttribute_and_AdHocUnionAttribute(string attributes)
   {
      // The source generator reports TTRESG063 for this type. A fix would produce a duplicate attribute (CS0579).
      var code = CreateSource("using Thinktecture;", attributes);

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(ComplexValueObjectAttribute).Assembly]);
   }

   [Fact]
   public async Task Should_not_trigger_when_generic_UnionAttribute_is_used_through_alias_of_constructed_type()
   {
      // The attribute name 'U' has no type argument list, so the code fix cannot keep the type arguments.
      var code = CreateSource("using U = Thinktecture.UnionAttribute<string, int>;", "U");

      await AnalyzerVerifier.VerifyAnalyzerAsync(code, [typeof(ComplexValueObjectAttribute).Assembly]);
   }
}
