using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Thinktecture.CodeAnalysis;

namespace Thinktecture.Runtime.Tests.NamedTypeSymbolExtensionsTests;

// ReSharper disable once InconsistentNaming
public class CSharp15GetContainingTypes : CompilationTestBase
{
   [Fact]
   public void Should_set_IsUnionDeclaration_when_containing_type_is_union_declaration()
   {
      var src = """
         namespace Test
         {
            public partial union Pet(int, string)
            {
               public partial struct Age;
            }
         }
         """ + CSharp15Polyfills.Source;

      var result = GetContainingTypes(src, "Test.Pet+Age");

      result.Should().HaveCount(1);
      result[0].Name.Should().Be("Pet");
      result[0].IsUnionDeclaration.Should().BeTrue();
      result[0].IsReferenceType.Should().BeFalse();
      result[0].IsRecord.Should().BeFalse();
      result[0].IsInterface.Should().BeFalse();
      result[0].GenericParameters.Should().BeEmpty();
   }

   [Fact]
   public void Should_set_IsUnionDeclaration_when_containing_type_is_generic_union_declaration()
   {
      var src = """
         namespace Test
         {
            public partial union Outcome<T>(T, string)
            {
               public partial struct Code;
            }
         }
         """ + CSharp15Polyfills.Source;

      var result = GetContainingTypes(src, "Test.Outcome`1+Code");

      result.Should().HaveCount(1);
      result[0].Name.Should().Be("Outcome");
      result[0].IsUnionDeclaration.Should().BeTrue();
      result[0].GenericParameters.Should().ContainSingle().Which.Name.Should().Be("T");
   }

   [Fact]
   public void Should_set_IsUnionDeclaration_when_union_declaration_has_a_second_part()
   {
      var src = """
         namespace Test
         {
            public partial union Pet(int, string);

            public partial union Pet
            {
               public partial struct Age;
            }
         }
         """ + CSharp15Polyfills.Source;

      var result = GetContainingTypes(src, "Test.Pet+Age");

      result.Should().ContainSingle().Which.IsUnionDeclaration.Should().BeTrue();
   }

   [Fact]
   public void Should_set_IsUnionDeclaration_only_for_union_level_when_class_is_nested_in_union_declaration()
   {
      var src = """
         namespace Test
         {
            public partial union Pet(int, string)
            {
               public partial class Inner
               {
                  public partial struct Age;
               }
            }
         }
         """ + CSharp15Polyfills.Source;

      var result = GetContainingTypes(src, "Test.Pet+Inner+Age");

      result.Should().HaveCount(2);
      result[0].Name.Should().Be("Pet");
      result[0].IsUnionDeclaration.Should().BeTrue();
      result[1].Name.Should().Be("Inner");
      result[1].IsUnionDeclaration.Should().BeFalse();
      result[1].IsReferenceType.Should().BeTrue();
   }

   [Fact]
   public void Should_set_IsUnionDeclaration_only_for_union_level_when_union_declaration_is_nested_in_class()
   {
      var src = """
         namespace Test
         {
            public partial class Outer
            {
               public partial union Pet(int, string)
               {
                  public partial struct Age;
               }
            }
         }
         """ + CSharp15Polyfills.Source;

      var result = GetContainingTypes(src, "Test.Outer+Pet+Age");

      result.Should().HaveCount(2);
      result[0].Name.Should().Be("Outer");
      result[0].IsUnionDeclaration.Should().BeFalse();
      result[1].Name.Should().Be("Pet");
      result[1].IsUnionDeclaration.Should().BeTrue();
   }

   [Theory]
   [InlineData("Test.PlainStruct+Age")]
   [InlineData("Test.RecordStruct+Age")]
   [InlineData("Test.ManualUnion+Age")]
   public void Should_not_set_IsUnionDeclaration_when_containing_type_is_not_declared_with_union_keyword(string metadataName)
   {
      // 'ManualUnion' follows the union pattern of C# 15 with the attribute of .NET. It is a struct declaration.
      var src = """
         #nullable enable
         namespace Test
         {
            public partial struct PlainStruct
            {
               public partial struct Age;
            }

            public partial record struct RecordStruct
            {
               public partial struct Age;
            }

            [System.Runtime.CompilerServices.Union]
            public partial struct ManualUnion : System.Runtime.CompilerServices.IUnion
            {
               public ManualUnion(int value) { Value = value; }
               public ManualUnion(string value) { Value = value; }
               public object? Value { get; }

               public partial struct Age;
            }
         }
         """ + CSharp15Polyfills.Source;

      var result = GetContainingTypes(src, metadataName);

      result.Should().ContainSingle().Which.IsUnionDeclaration.Should().BeFalse();
   }

   private ImmutableArray<ContainingTypeState> GetContainingTypes(string source, string metadataName)
   {
      var compilation = CreateCompilation(source);
      var type = GetTypeSymbol(compilation, metadataName);

      return type.GetContainingTypes(TestContext.Current.CancellationToken);
   }
}
