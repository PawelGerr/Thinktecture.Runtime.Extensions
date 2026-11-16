using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Thinktecture.CodeAnalysis.AdHocUnions;
using Thinktecture.CodeAnalysis.ObjectFactories;
using Thinktecture.CodeAnalysis.ValueObjects;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

public class CSharp15SourceGeneratorTests : SourceGeneratorTestsBase
{
   private const string _NATIVE_TYPES = """

      namespace Thinktecture.Tests
      {
         public sealed record Cat(string Name);
         public sealed record Dog(string Name);
         public union NativePet(Cat, Dog);

         public closed record Shape;
         public sealed record Circle : Shape;

         public static class Usage
         {
            public static string Describe(NativePet pet) => pet switch { Cat => "cat", Dog => "dog" };
            public static string Describe(Shape shape) => shape switch { Circle => "circle" };
         }
      }
      """ + CSharp15Polyfills.Source;

   public CSharp15SourceGeneratorTests(ITestOutputHelper output)
      : base(output, 37_000)
   {
   }

   [Fact]
   public void Should_generate_ad_hoc_union_when_source_contains_native_union_and_closed_type()
   {
      var source = """
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [AdHocUnion<NativePet, int>]
            public partial struct TestUnion;
         }
         """ + _NATIVE_TYPES;

      var outputs = GetGeneratedOutputs<AdHocUnionSourceGenerator>(source, typeof(AdHocUnionAttribute<,>).Assembly);

      outputs.Should().ContainSingle().Which.Key.Should().Contain("Thinktecture.Tests.TestUnion.AdHocUnion.g.cs");
   }

   [Fact]
   public void Should_not_generate_ad_hoc_union_when_attribute_is_on_union_declaration()
   {
      var source = """
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public sealed record Cat(string Name);
            public sealed record Dog(string Name);

            [AdHocUnion<Cat, Dog>]
            public partial union Pet(Cat, Dog);
         }
         """ + CSharp15Polyfills.Source;

      var outputs = GetGeneratedOutputs<AdHocUnionSourceGenerator>(source, typeof(AdHocUnionAttribute<,>).Assembly);

      outputs.Should().BeEmpty();
   }

   [Fact]
   public void Should_not_generate_value_object_when_attribute_is_on_union_declaration()
   {
      var source = """
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public sealed record Cat(string Name);
            public sealed record Dog(string Name);

            [ValueObject<int>]
            public partial union KeyedPet(Cat, Dog);

            [ComplexValueObject]
            public partial union ComplexPet(Cat, Dog);
         }
         """ + CSharp15Polyfills.Source;

      var outputs = GetGeneratedOutputs<ValueObjectSourceGenerator>(source, typeof(ComplexValueObjectAttribute).Assembly);

      outputs.Should().BeEmpty();
   }

   [Fact]
   public void Should_not_generate_object_factory_when_attribute_is_on_union_declaration()
   {
      var source = """
         #nullable enable
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public sealed record Cat(string Name);
            public sealed record Dog(string Name);

            [ObjectFactory<string>(UseForSerialization = SerializationFrameworks.All)]
            public partial union Pet(Cat, Dog)
            {
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out Pet item)
               {
                  item = new Cat(value ?? "");
                  return null;
               }

               public string ToValue() => "cat";
            }
         }
         """ + CSharp15Polyfills.Source;

      var outputs = GetGeneratedOutputs<ObjectFactorySourceGenerator>(source, typeof(ObjectFactoryAttribute<>).Assembly);

      outputs.Should().BeEmpty();
   }

   [Fact]
   public void Should_bind_native_union_and_closed_type_when_parsed_with_default_options()
   {
      var tree = CSharpSyntaxTree.ParseText(_NATIVE_TYPES, cancellationToken: TestContext.Current.CancellationToken);
      var root = tree.GetRoot(TestContext.Current.CancellationToken);

      root.DescendantNodes().OfType<UnionDeclarationSyntax>().Should().ContainSingle();
      root.DescendantNodes().OfType<RecordDeclarationSyntax>().Should().ContainSingle(r => r.Modifiers.Any(SyntaxKind.ClosedKeyword));

      var references = System.AppDomain.CurrentDomain.GetAssemblies()
                             .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
                             .Select(a => (MetadataReference)MetadataReference.CreateFromFile(a.Location));
      var compilation = CSharpCompilation.Create("Test", [tree], references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

      // CS8509 would mean that the compiler does not treat the types as a union and as a closed hierarchy.
      compilation.GetDiagnostics(TestContext.Current.CancellationToken)
                 .Where(d => d.Severity == DiagnosticSeverity.Error || d.Id == "CS8509")
                 .Should().BeEmpty();

      var union = compilation.GetTypeByMetadataName("Thinktecture.Tests.NativePet");
      union.Should().NotBeNull();
      union!.AllInterfaces.Select(i => i.ToDisplayString()).Should().Contain("System.Runtime.CompilerServices.IUnion");
   }
}
