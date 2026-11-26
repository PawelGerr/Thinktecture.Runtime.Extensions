using System.Reflection;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.CodeRefactoringVerifier<Thinktecture.CodeAnalysis.Refactorings.SkipCSharpUnionRefactoringProvider>;

namespace Thinktecture.Runtime.Tests.Refactorings;

// The test compilation runs no source generator. A user-written union attribute needs the members that the generator
// would generate, therefore such a test declares them in a second partial declaration.
// In a real compilation the generator adds the union attribute to a union without obstacle, and the action is then not offered.
// Therefore the positive tests use unions with an obstacle (the duplicated member type 'string'), the case that the action exists for.
public class CSharp15SkipCSharpUnionRefactoringTests
{
   private static readonly Assembly[] _references = [typeof(AdHocUnionAttribute<,>).Assembly];

   private const string _WRITTEN_UNION_ATTRIBUTE_DECLARATION = """

         [System.Runtime.CompilerServices.Union]
         public partial class TestUnion
         {
            public TestUnion(string value) { }
            public TestUnion(int value) { }
            public object Value => null!;
         }
      """;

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

   // The columns are: the attribute with the caret, the expected attribute after the refactoring.
   [Theory]
   [InlineData("[[||]AdHocUnion<string, string>]", "[AdHocUnion<string, string>(SkipCSharpUnion = true)]")]
   [InlineData("[[||]AdHocUnion<string, string>(T1Name = \"Text\", T2Name = \"Other\")]", "[AdHocUnion<string, string>(T1Name = \"Text\", T2Name = \"Other\", SkipCSharpUnion = true)]")]
   [InlineData("[[||]AdHocUnion(typeof(string), typeof(string))]", "[AdHocUnion(typeof(string), typeof(string), SkipCSharpUnion = true)]")]
   [InlineData("[[||]Union<string, string>]", "[Union<string, string>(SkipCSharpUnion = true)]")]
   [InlineData("[[||]AdHocUnion<string, string>(SkipCSharpUnion = false)]", "[AdHocUnion<string, string>(SkipCSharpUnion = true)]")]
   // The new argument takes the trailing trivia of the former last argument.
   [InlineData("[[||]AdHocUnion<string, string>(T1Name = \"Text\" /* last */)]", "[AdHocUnion<string, string>(T1Name = \"Text\", SkipCSharpUnion = true /* last */)]")]
   [InlineData("[[||]AdHocUnion<string, string>()]", "[AdHocUnion<string, string>(SkipCSharpUnion = true)]")]
   public async Task Should_set_SkipCSharpUnion_when_caret_is_in_attribute(string attribute, string expectedAttribute)
   {
      var source = CreateSource($"""
                                       {attribute}
                                       public partial class TestUnion;
                                    """);
      var fixedSource = CreateSource($"""
                                            {expectedAttribute}
                                            public partial class TestUnion;
                                         """);

      await Verifier.VerifyRefactoringAsync(source, fixedSource, _references);
   }

   [Fact]
   public async Task Should_set_SkipCSharpUnion_when_caret_is_on_type_identifier()
   {
      var source = CreateSource("""
                                   [AdHocUnion<string, string>]
                                   public partial class [||]TestUnion;
                                """);
      var fixedSource = CreateSource("""
                                        [AdHocUnion<string, string>(SkipCSharpUnion = true)]
                                        public partial class TestUnion;
                                     """);

      await Verifier.VerifyRefactoringAsync(source, fixedSource, _references);
   }

   // The provider has no obstacle logic: without generated code it offers the action also for a union that fits a C# union.
   [Fact]
   public async Task Should_set_SkipCSharpUnion_when_compilation_has_no_generated_code()
   {
      var source = CreateSource("""
                                   [[||]AdHocUnion<string, int>]
                                   public partial class TestUnion;
                                """);
      var fixedSource = CreateSource("""
                                        [AdHocUnion<string, int>(SkipCSharpUnion = true)]
                                        public partial class TestUnion;
                                     """);

      await Verifier.VerifyRefactoringAsync(source, fixedSource, _references);
   }

   [Fact]
   public async Task Should_not_offer_refactoring_when_SkipCSharpUnion_is_true()
   {
      var source = CreateSource("""
                                   [[||]AdHocUnion<string, int>(SkipCSharpUnion = true)]
                                   public partial class TestUnion;
                                """);

      await Verifier.VerifyNoRefactoringAsync(source, _references);
   }

   [Fact]
   public async Task Should_not_offer_refactoring_when_union_attribute_is_written()
   {
      var source = CreateSource("""
                                   [[||]AdHocUnion<string, int>]
                                   public partial class TestUnion;
                                """ + _WRITTEN_UNION_ATTRIBUTE_DECLARATION);

      await Verifier.VerifyNoRefactoringAsync(source, _references);
   }

   [Fact]
   public async Task Should_not_offer_refactoring_when_project_compiles_as_csharp_14()
   {
      var source = CreateSource("""
                                   [[||]AdHocUnion<string, int>]
                                   public partial class TestUnion;
                                """);

      await Verifier.VerifyNoRefactoringAsync(source, _references, LanguageVersion.CSharp14);
   }

   [Fact]
   public async Task Should_not_offer_refactoring_when_union_attribute_type_is_missing()
   {
      var source = CreateSource("""
                                   [[||]AdHocUnion<string, int>]
                                   public partial class TestUnion;
                                """,
                                withPolyfills: false);

      await Verifier.VerifyNoRefactoringAsync(source, _references);
   }

   [Fact]
   public async Task Should_not_offer_refactoring_when_caret_is_in_RegularUnion_attribute()
   {
      var source = CreateSource("""
                                   [[||]RegularUnion]
                                   public partial class Shape
                                   {
                                      public sealed class Circle : Shape;
                                   }
                                """);

      await Verifier.VerifyNoRefactoringAsync(source, _references);
   }

   [Fact]
   public async Task Should_not_offer_refactoring_when_caret_is_in_SmartEnum_attribute()
   {
      var source = CreateSource("""
                                   [[||]SmartEnum<int>]
                                   public partial class Category;
                                """);

      await Verifier.VerifyNoRefactoringAsync(source, _references);
   }

   [Fact]
   public async Task Should_not_offer_refactoring_when_caret_is_on_identifier_of_declaration_without_attribute()
   {
      var source = CreateSource("""
                                   [AdHocUnion<string, int>]
                                   public partial class TestUnion;

                                   public partial class [||]TestUnion;
                                """);

      await Verifier.VerifyNoRefactoringAsync(source, _references);
   }
}
