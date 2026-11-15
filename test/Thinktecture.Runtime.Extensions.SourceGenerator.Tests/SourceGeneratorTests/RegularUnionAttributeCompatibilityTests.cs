using System.Linq;
using Microsoft.CodeAnalysis;
using Thinktecture.CodeAnalysis.RegularUnions;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

// The sources of this class use the non-generic UnionAttribute on purpose.
public class RegularUnionAttributeCompatibilityTests : SourceGeneratorTestsBase
{
   private const string _ALL_SETTINGS = "(SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads, MapMethods = SwitchMapMethodsGeneration.None, ConversionFromValue = ConversionOperatorsGeneration.Explicit, SwitchMapStateParameterName = \"ctx\", NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)";

   public RegularUnionAttributeCompatibilityTests(ITestOutputHelper output)
      : base(output, 37_000)
   {
   }

   private static string CreateSource(string attributes)
   {
      return $$"""
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            {{attributes}}
            public partial class TestUnion
            {
               public sealed class First : TestUnion;

               public sealed class Second(string value) : TestUnion
               {
                  public string Value => value;
               }
            }
         }
         """;
   }

   [Theory]
   [InlineData("")]
   [InlineData(_ALL_SETTINGS)]
   public void Should_generate_same_code_when_type_has_UnionAttribute(string arguments)
   {
      var expected = GetGeneratedOutputs<RegularUnionSourceGenerator>(CreateSource($"[RegularUnion{arguments}]"), typeof(ComplexValueObjectAttribute).Assembly);
      var actual = GetGeneratedOutputs<RegularUnionSourceGenerator>(CreateSource($"[Union{arguments}]"), typeof(ComplexValueObjectAttribute).Assembly);

      expected.Should().ContainSingle();
      expected.Keys.Single().Should().EndWith("Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
      actual.Should().ContainSingle();
      actual.Keys.Single().Should().Be(expected.Keys.Single());
      actual.Values.Single().Should().Be(expected.Values.Single());
   }

   [Fact]
   public void Should_apply_settings_when_type_has_RegularUnionAttribute()
   {
      var withDefaults = GetGeneratedOutputs<RegularUnionSourceGenerator>(CreateSource("[RegularUnion]"), typeof(ComplexValueObjectAttribute).Assembly);
      var withSettings = GetGeneratedOutputs<RegularUnionSourceGenerator>(CreateSource($"[RegularUnion{_ALL_SETTINGS}]"), typeof(ComplexValueObjectAttribute).Assembly);

      withDefaults.Values.Single().Should().Contain(" Map<").And.NotContain("SwitchPartially").And.Contain("implicit operator");
      withSettings.Values.Single().Should().NotContain(" Map<").And.Contain("SwitchPartially").And.Contain("ctx").And.Contain("explicit operator").And.NotContain("implicit operator");
   }

   [Theory]
   [InlineData("[Union, RegularUnion]")]
   [InlineData("[RegularUnion, Union]")]
   [InlineData("[RegularUnion(SwitchMethods = SwitchMapMethodsGeneration.None)]\n   [Union(MapMethods = SwitchMapMethodsGeneration.None)]")]
   public void Should_report_TTRESG066_and_generate_nothing_when_type_has_both_regular_union_attributes(string attributes)
   {
      var result = GetGeneratedOutputsWithDiagnostics<RegularUnionSourceGenerator>(CreateSource(attributes), typeof(ComplexValueObjectAttribute).Assembly);

      result.Outputs.Should().BeEmpty();

      var diagnostic = result.GeneratorDiagnostics.Should().ContainSingle().Subject;
      diagnostic.Id.Should().Be("TTRESG066");
      diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
      diagnostic.GetMessage().Should().Be("The type 'TestUnion' must not have more than one RegularUnionAttribute/UnionAttribute/AdHocUnionAttribute");
   }

   [Fact]
   public void Should_report_TTRESG066_and_generate_nothing_when_both_regular_union_attributes_are_on_different_partial_declarations()
   {
      const string source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class First : TestUnion;
            }

            [Union]
            public partial class TestUnion;
         }
         """;

      var result = GetGeneratedOutputsWithDiagnostics<RegularUnionSourceGenerator>(source, typeof(ComplexValueObjectAttribute).Assembly);

      result.Outputs.Should().BeEmpty();

      var diagnostic = result.GeneratorDiagnostics.Should().ContainSingle().Subject;
      diagnostic.Id.Should().Be("TTRESG066");
      diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
      diagnostic.GetMessage().Should().Be("The type 'TestUnion' must not have more than one RegularUnionAttribute/UnionAttribute/AdHocUnionAttribute");
   }

   [Theory]
   [InlineData("[RegularUnion, Union<string, int>]")]
   [InlineData("[Union, Union<string, int>]")]
   public void Should_report_TTRESG063_when_type_has_regular_and_ad_hoc_union_attribute(string attributes)
   {
      var result = GetGeneratedOutputsWithDiagnostics<RegularUnionSourceGenerator>(CreateSource(attributes), typeof(ComplexValueObjectAttribute).Assembly);

      result.GeneratorDiagnostics.Should().ContainSingle(d => d.Id == "TTRESG063");
      result.GeneratorDiagnostics.Should().NotContain(d => d.Id == "CS8785");
   }
}
