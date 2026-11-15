using System.Text;
using Thinktecture.CodeAnalysis;

namespace Thinktecture.Runtime.Tests.StringBuilderExtensionsTests;

public class RenderContainingTypesStart
{
   [Fact]
   public void Should_render_nothing_for_empty_list()
   {
      var sb = new StringBuilder();
      sb.RenderContainingTypesStart([]);
      sb.ToString().Should().BeEmpty();
   }

   [Theory]
   [InlineData(true, true, "record")]
   [InlineData(true, false, "class")]
   [InlineData(false, true, "record struct")]
   [InlineData(false, false, "struct")]
   public void Should_render_type_kinds_and_names(bool isReference, bool isRecord, string kind)
   {
      var sb = new StringBuilder();
      var ct = new ContainingTypeState("Outer", isReference, isRecord, false, [], false);
      sb.RenderContainingTypesStart([ct]);
      sb.ToString().Should().Be($"\npartial {kind} Outer\n{{");
   }

   [Fact]
   public void Should_render_interface_containing_type()
   {
      var sb = new StringBuilder();
      var ct = new ContainingTypeState("IOuter", isReferenceType: true, isRecord: false, genericParameters: [], isInterface: true, isUnionDeclaration: false);
      sb.RenderContainingTypesStart([ct]);
      sb.ToString().Should().Be("\npartial interface IOuter\n{");
   }

   [Fact]
   public void Should_render_generics_of_containing_types()
   {
      var sb = new StringBuilder();
      var gen = new GenericTypeParameterState("T", []);
      var ct = new ContainingTypeState("Outer", isReferenceType: true, isRecord: false, isInterface: false, genericParameters: [gen], isUnionDeclaration: false);
      sb.RenderContainingTypesStart([ct]);
      sb.ToString().Should().Be("\npartial class Outer<T>\n{");
   }

   [Fact]
   public void Should_render_union_when_containing_type_is_union_declaration()
   {
      var sb = new StringBuilder();
      var ct = new ContainingTypeState("Outer", isReferenceType: false, isRecord: false, isInterface: false, genericParameters: [], isUnionDeclaration: true);
      sb.RenderContainingTypesStart([ct]);
      sb.ToString().Should().Be("\npartial union Outer\n{");
   }

   [Fact]
   public void Should_render_generics_when_containing_type_is_generic_union_declaration()
   {
      var sb = new StringBuilder();
      var gen = new GenericTypeParameterState("T", []);
      var ct = new ContainingTypeState("Outer", isReferenceType: false, isRecord: false, isInterface: false, genericParameters: [gen], isUnionDeclaration: true);
      sb.RenderContainingTypesStart([ct]);
      sb.ToString().Should().Be("\npartial union Outer<T>\n{");
   }

   [Fact]
   public void Should_render_union_when_other_kind_flags_are_set_as_well()
   {
      var sb = new StringBuilder();
      var ct = new ContainingTypeState("Outer", isReferenceType: true, isRecord: true, isInterface: true, genericParameters: [], isUnionDeclaration: true);
      sb.RenderContainingTypesStart([ct]);
      sb.ToString().Should().Be("\npartial union Outer\n{");
   }
}
