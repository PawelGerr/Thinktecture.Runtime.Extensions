using System;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Thinktecture.CodeAnalysis.AdHocUnions;
using Thinktecture.CodeAnalysis.Annotations;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.CodeFixVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer, Thinktecture.CodeAnalysis.CodeFixes.ThinktectureRuntimeExtensionsCodeFixProvider>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// The source generator reports TTRESG086 at the type identifier, therefore the tests run the generator.
// The code fix of the analyzer project sets 'SkipCSharpUnion = true' on the ad hoc union attribute.
// ReSharper disable once InconsistentNaming
public class CSharp15_TTRESG086_AdHocUnionNotCompatibleWithCSharpUnion
{
   private const string _DIAGNOSTIC_ID = "TTRESG086";

   private static readonly Type[] _generators = [typeof(AdHocUnionSourceGenerator), typeof(AnnotationsSourceGenerator)];

   private static string CreateSource(string declarations, bool withPolyfills = true)
   {
      var source = $$"""
         #nullable enable
         using System;
         using Thinktecture;

         namespace TestNamespace
         {
         {{declarations}}
         }
         """;

      return withPolyfills ? source + CSharp15Polyfills.Source : source;
   }

   private static string CreateUnion(string attribute, string name = "TestUnion", int location = 0, bool withMarkup = true)
   {
      var identifier = withMarkup ? $"{{|#{location}:{name}|}}" : name;

      return $"""
                 {attribute}
                 public partial class {identifier};
              """;
   }

   private static DiagnosticResult Expect(int location = 0)
   {
      return new DiagnosticResult(_DIAGNOSTIC_ID, DiagnosticSeverity.Error).WithLocation(location);
   }

   private static Task VerifySingleDocumentAsync(string attribute, string fixedAttribute, params DiagnosticResult[] expected)
   {
      var source = CreateSource(CreateUnion(attribute));
      var fixedSource = CreateSource(CreateUnion(fixedAttribute, withMarkup: false));

      return Verifier.VerifyCodeFixAsync([("Test0.cs", source)],
                                         [("Test0.cs", fixedSource)],
                                         [typeof(AdHocUnionAttribute<,>).Assembly],
                                         _generators,
                                         null,
                                         null,
                                         expected);
   }

   [Fact]
   public async Task Should_add_argument_list()
   {
      await VerifySingleDocumentAsync("[AdHocUnion<string, string>]",
                                      "[AdHocUnion<string, string>(SkipCSharpUnion = true)]",
                                      Expect());
   }

   [Fact]
   public async Task Should_append_argument_after_named_arguments()
   {
      await VerifySingleDocumentAsync("[AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)]",
                                      "[AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private, SkipCSharpUnion = true)]",
                                      Expect());
   }

   [Fact]
   public async Task Should_append_argument_after_positional_arguments()
   {
      await VerifySingleDocumentAsync("[AdHocUnion(typeof(string), typeof(string))]",
                                      "[AdHocUnion(typeof(string), typeof(string), SkipCSharpUnion = true)]",
                                      Expect());
   }

   [Fact]
   public async Task Should_add_argument_to_generic_UnionAttribute()
   {
      // The analyzer reports TTRESG1002 on the generic 'Union' attribute, and its code fix would replace the name.
      // The pragma suppresses it, so that TTRESG086 is the only fixable diagnostic and its fix runs on 'Union<T1, T2>'.
      const string pragma = "#pragma warning disable TTRESG1002\n   ";

      await VerifySingleDocumentAsync(pragma + "[Union<string, string>]",
                                      pragma + "[Union<string, string>(SkipCSharpUnion = true)]",
                                      Expect());
   }

   [Fact]
   public async Task Should_replace_false_value()
   {
      await VerifySingleDocumentAsync("[AdHocUnion<string, string>(SkipCSharpUnion = false)]",
                                      "[AdHocUnion<string, string>(SkipCSharpUnion = true)]",
                                      Expect());
   }

   [Fact]
   public async Task Should_offer_one_fix_when_type_has_two_obstacles()
   {
      // The duplicated member type and the private constructors are two obstacles of one diagnostic.
      await VerifySingleDocumentAsync("[AdHocUnion<string, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)]",
                                      "[AdHocUnion<string, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private, SkipCSharpUnion = true)]",
                                      Expect());
   }

   [Fact]
   public async Task Should_fix_all_types_of_document()
   {
      var source = CreateSource(CreateUnion("[AdHocUnion<string, string>]", "First", 0) + "\n"
                                + CreateUnion("[AdHocUnion<int, string>(ValueMemberName = \"Raw\")]", "Second", 1) + "\n"
                                + CreateUnion("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)]", "Third", 2));
      var fixedSource = CreateSource(CreateUnion("[AdHocUnion<string, string>(SkipCSharpUnion = true)]", "First", withMarkup: false) + "\n"
                                     + CreateUnion("[AdHocUnion<int, string>(ValueMemberName = \"Raw\", SkipCSharpUnion = true)]", "Second", withMarkup: false) + "\n"
                                     + CreateUnion("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None, SkipCSharpUnion = true)]", "Third", withMarkup: false));

      await Verifier.VerifyCodeFixAsync([("Test0.cs", source)],
                                        [("Test0.cs", fixedSource)],
                                        [typeof(AdHocUnionAttribute<,>).Assembly],
                                        _generators,
                                        3,
                                        null,
                                        Expect(0), Expect(1), Expect(2));
   }

   [Fact]
   public async Task Should_fix_all_types_of_two_documents()
   {
      // The support types of C# 15 are declared once per compilation, therefore only the first document contains them.
      var first = CreateSource(CreateUnion("[AdHocUnion<string, string>]", "First", 0));
      var second = CreateSource(CreateUnion("[AdHocUnion<int, string>(ValueMemberName = \"Raw\")]", "Second", 1), withPolyfills: false);
      var fixedFirst = CreateSource(CreateUnion("[AdHocUnion<string, string>(SkipCSharpUnion = true)]", "First", withMarkup: false));
      var fixedSecond = CreateSource(CreateUnion("[AdHocUnion<int, string>(ValueMemberName = \"Raw\", SkipCSharpUnion = true)]", "Second", withMarkup: false), withPolyfills: false);

      await Verifier.VerifyCodeFixAsync([("Test0.cs", first), ("Test1.cs", second)],
                                        [("Test0.cs", fixedFirst), ("Test1.cs", fixedSecond)],
                                        [typeof(AdHocUnionAttribute<,>).Assembly],
                                        _generators,
                                        null,
                                        null,
                                        Expect(0), Expect(1));
   }
}
