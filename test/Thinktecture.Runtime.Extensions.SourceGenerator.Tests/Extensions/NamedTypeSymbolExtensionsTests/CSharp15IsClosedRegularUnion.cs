namespace Thinktecture.Runtime.Tests.NamedTypeSymbolExtensionsTests;

// ReSharper disable once InconsistentNaming
public class CSharp15IsClosedRegularUnion : CompilationTestBase
{
   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public void Should_return_false_when_type_has_no_regular_union_attribute(bool supportsClosedTypes)
   {
      var src = """
         namespace Test
         {
            public partial class TestUnion
            {
            }
         }
         """;

      IsClosedRegularUnion(src, supportsClosedTypes).Should().BeFalse();
   }

   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public void Should_return_value_of_supportsClosedTypes_when_union_has_no_modifier(bool supportsClosedTypes)
   {
      var src = """
         using Thinktecture;

         namespace Test
         {
            [RegularUnion]
            public partial class TestUnion
            {
            }
         }
         """;

      IsClosedRegularUnion(src, supportsClosedTypes).Should().Be(supportsClosedTypes);
   }

   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public void Should_return_false_when_union_is_declared_abstract(bool supportsClosedTypes)
   {
      var src = """
         using Thinktecture;

         namespace Test
         {
            [RegularUnion]
            public abstract partial class TestUnion
            {
            }
         }
         """;

      IsClosedRegularUnion(src, supportsClosedTypes).Should().BeFalse();
   }

   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public void Should_return_true_when_union_is_declared_closed(bool supportsClosedTypes)
   {
      var src = """
         using Thinktecture;

         namespace Test
         {
            [RegularUnion]
            public closed partial class TestUnion
            {
            }
         }
         """ + CSharp15Polyfills.Source;

      IsClosedRegularUnion(src, supportsClosedTypes).Should().BeTrue();
   }

   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public void Should_return_true_when_closed_is_on_second_partial_declaration(bool supportsClosedTypes)
   {
      var src = """
         using Thinktecture;

         namespace Test
         {
            [RegularUnion]
            public partial class TestUnion
            {
            }

            public closed partial class TestUnion;
         }
         """ + CSharp15Polyfills.Source;

      IsClosedRegularUnion(src, supportsClosedTypes).Should().BeTrue();
   }

   [Fact]
   public void Should_count_non_generic_Union_attribute_as_regular_union_attribute()
   {
      var src = """
         namespace Test
         {
            [Thinktecture.Union]
            public partial class TestUnion
            {
            }
         }
         """;

      IsClosedRegularUnion(src, true).Should().BeTrue();
   }

   private bool IsClosedRegularUnion(string source, bool supportsClosedTypes)
   {
      var compilation = CreateCompilation(source);
      var type = GetTypeSymbol(compilation, "Test.TestUnion");

      return type.IsClosedRegularUnion(supportsClosedTypes, TestContext.Current.CancellationToken);
   }
}
