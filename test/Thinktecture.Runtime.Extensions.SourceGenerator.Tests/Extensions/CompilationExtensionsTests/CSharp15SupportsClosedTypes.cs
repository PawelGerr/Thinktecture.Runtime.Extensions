using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Thinktecture.Runtime.Tests.CompilationExtensionsTests;

public class CSharp15SupportsClosedTypes
{
   private const string _CONSUMER_SOURCE = "public class Consumer;";

   private const string _INTERNAL_ATTRIBUTE = """
      namespace System.Runtime.CompilerServices
      {
         internal sealed class IsClosedTypeAttribute : System.Attribute;
      }
      """;

   private const string _PUBLIC_ATTRIBUTE = """
      namespace System.Runtime.CompilerServices
      {
         public sealed class IsClosedTypeAttribute : System.Attribute;
      }
      """;

   private const string _ATTRIBUTE_WITH_PRIVATE_CONSTRUCTOR = """
      namespace System.Runtime.CompilerServices
      {
         internal sealed class IsClosedTypeAttribute : System.Attribute
         {
            private IsClosedTypeAttribute() { }
         }
      }
      """;

   private const string _ATTRIBUTE_WITH_PARAMETER_ONLY = """
      namespace System.Runtime.CompilerServices
      {
         internal sealed class IsClosedTypeAttribute : System.Attribute
         {
            public IsClosedTypeAttribute(int value) { }
         }
      }
      """;

   private const string _INTERNALS_VISIBLE_TO_CONSUMER = """
      [assembly: System.Runtime.CompilerServices.InternalsVisibleTo("consumer")]

      """;

   [Fact]
   public void Should_return_false_when_language_version_is_csharp_14()
   {
      var compilation = CreateConsumer(_INTERNAL_ATTRIBUTE, LanguageVersion.CSharp14);

      compilation.SupportsClosedTypes().Should().BeFalse();
   }

   [Fact]
   public void Should_return_false_when_attribute_is_missing()
   {
      var compilation = CreateConsumer(_CONSUMER_SOURCE, LanguageVersion.Default);

      compilation.SupportsClosedTypes().Should().BeFalse();
   }

   [Fact]
   public void Should_return_true_when_internal_attribute_is_in_source()
   {
      var compilation = CreateConsumer(_INTERNAL_ATTRIBUTE, LanguageVersion.Default);

      compilation.SupportsClosedTypes().Should().BeTrue();
   }

   [Fact]
   public void Should_return_true_when_language_version_is_preview()
   {
      var compilation = CreateConsumer(_INTERNAL_ATTRIBUTE, LanguageVersion.Preview);

      compilation.SupportsClosedTypes().Should().BeTrue();
   }

   [Fact]
   public void Should_return_false_when_parameterless_constructor_is_private()
   {
      var compilation = CreateConsumer(_ATTRIBUTE_WITH_PRIVATE_CONSTRUCTOR, LanguageVersion.Default);

      compilation.SupportsClosedTypes().Should().BeFalse();
   }

   [Fact]
   public void Should_return_false_when_attribute_has_only_constructor_with_parameter()
   {
      var compilation = CreateConsumer(_ATTRIBUTE_WITH_PARAMETER_ONLY, LanguageVersion.Default);

      compilation.SupportsClosedTypes().Should().BeFalse();
   }

   [Fact]
   public void Should_return_true_when_public_attribute_is_in_referenced_assembly()
   {
      var compilation = CreateConsumer(_CONSUMER_SOURCE, LanguageVersion.Default, CreateLibrary("libA", _PUBLIC_ATTRIBUTE));

      compilation.SupportsClosedTypes().Should().BeTrue();
   }

   [Fact]
   public void Should_return_false_when_internal_attribute_is_in_referenced_assembly_without_InternalsVisibleTo()
   {
      var compilation = CreateConsumer(_CONSUMER_SOURCE, LanguageVersion.Default, CreateLibrary("libA", _INTERNAL_ATTRIBUTE));

      compilation.SupportsClosedTypes().Should().BeFalse();
   }

   [Fact]
   public void Should_return_true_when_internal_attribute_is_in_referenced_assembly_with_InternalsVisibleTo()
   {
      var compilation = CreateConsumer(_CONSUMER_SOURCE, LanguageVersion.Default, CreateLibrary("libA", _INTERNALS_VISIBLE_TO_CONSUMER + _INTERNAL_ATTRIBUTE));

      compilation.SupportsClosedTypes().Should().BeTrue();
   }

   [Fact]
   public void Should_return_false_when_internal_attribute_is_in_two_referenced_assemblies_with_InternalsVisibleTo()
   {
      var compilation = CreateConsumer(_CONSUMER_SOURCE,
                                       LanguageVersion.Default,
                                       CreateLibrary("libA", _INTERNALS_VISIBLE_TO_CONSUMER + _INTERNAL_ATTRIBUTE),
                                       CreateLibrary("libB", _INTERNALS_VISIBLE_TO_CONSUMER + _INTERNAL_ATTRIBUTE));

      compilation.SupportsClosedTypes().Should().BeFalse();
   }

   [Fact]
   public void Should_return_true_when_internal_attribute_is_in_two_referenced_assemblies_and_in_source()
   {
      var compilation = CreateConsumer(_INTERNAL_ATTRIBUTE,
                                       LanguageVersion.Default,
                                       CreateLibrary("libA", _INTERNALS_VISIBLE_TO_CONSUMER + _INTERNAL_ATTRIBUTE),
                                       CreateLibrary("libB", _INTERNALS_VISIBLE_TO_CONSUMER + _INTERNAL_ATTRIBUTE));

      compilation.SupportsClosedTypes().Should().BeTrue();
   }

   private static CSharpCompilation CreateConsumer(
      string source,
      LanguageVersion languageVersion,
      params MetadataReference[] libraries)
   {
      return CSharpCompilation.Create("consumer",
                                      [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(languageVersion))],
                                      [MetadataReference.CreateFromFile(typeof(object).Assembly.Location), .. libraries],
                                      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
   }

   private static MetadataReference CreateLibrary(string assemblyName, string source)
   {
      return CSharpCompilation.Create(assemblyName,
                                      [CSharpSyntaxTree.ParseText(source)],
                                      [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
                                      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
                              .ToMetadataReference();
   }
}
