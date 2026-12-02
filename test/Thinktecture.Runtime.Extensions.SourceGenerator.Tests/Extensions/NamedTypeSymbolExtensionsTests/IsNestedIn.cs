namespace Thinktecture.Runtime.Tests.NamedTypeSymbolExtensionsTests;

public class IsNestedIn : CompilationTestBase
{
   private const string _SOURCE = """
      namespace Test
      {
         public class Outer
         {
            public class Inner
            {
               public class Deep
               {
               }
            }

            public class Sibling
            {
            }
         }

         public class Other
         {
         }

         public class GenericOuter<T>
         {
            public class Inner
            {
            }
         }
      }
      """;

   [Fact]
   public void Should_return_true_when_type_is_nested_directly()
   {
      IsTypeNestedIn("Test.Outer+Inner", "Test.Outer").Should().BeTrue();
   }

   [Fact]
   public void Should_return_true_when_type_is_nested_two_levels_deep()
   {
      IsTypeNestedIn("Test.Outer+Inner+Deep", "Test.Outer").Should().BeTrue();
   }

   [Fact]
   public void Should_return_false_when_type_is_sibling()
   {
      IsTypeNestedIn("Test.Outer+Sibling", "Test.Outer+Inner").Should().BeFalse();
   }

   [Fact]
   public void Should_return_false_when_type_is_not_nested()
   {
      IsTypeNestedIn("Test.Other", "Test.Outer").Should().BeFalse();
   }

   [Fact]
   public void Should_return_false_when_type_is_the_container_itself()
   {
      IsTypeNestedIn("Test.Outer", "Test.Outer").Should().BeFalse();
   }

   [Fact]
   public void Should_return_true_when_type_is_nested_in_generic_type_definition()
   {
      IsTypeNestedIn("Test.GenericOuter`1+Inner", "Test.GenericOuter`1").Should().BeTrue();
   }

   private bool IsTypeNestedIn(string typeMetadataName, string containerMetadataName)
   {
      var compilation = CreateCompilation(_SOURCE);
      var type = GetTypeSymbol(compilation, typeMetadataName);
      var container = GetTypeSymbol(compilation, containerMetadataName);

      return type.IsNestedIn(container);
   }
}
