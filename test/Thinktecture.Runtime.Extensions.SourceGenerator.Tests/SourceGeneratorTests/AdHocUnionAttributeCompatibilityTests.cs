using System.Linq;
using Microsoft.CodeAnalysis;
using Thinktecture.CodeAnalysis.AdHocUnions;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

// The sources of this class use the generic UnionAttribute on purpose.
public class AdHocUnionAttributeCompatibilityTests : SourceGeneratorTestsBase
{
   private const string _BASE_SETTINGS = "DefaultStringComparison = StringComparison.Ordinal, SkipToString = true, ConstructorAccessModifier = UnionConstructorAccessModifier.Internal, ConversionFromValue = ConversionOperatorsGeneration.Explicit, ConversionToValue = ConversionOperatorsGeneration.None, SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads, MapMethods = SwitchMapMethodsGeneration.None, SwitchMapStateParameterName = \"ctx\", SkipEqualityComparison = true, FactoryMethodGeneration = FactoryMethodGeneration.Always, ValueMemberAccessModifier = AccessModifier.Internal, ValueMemberName = \"Raw\"";

   public AdHocUnionAttributeCompatibilityTests(ITestOutputHelper output)
      : base(output, 37_000)
   {
   }

   private static string CreateSource(string attributes, string declaration = "public partial class TestUnion;")
   {
      return $$"""
         using System;
         using System.Collections.Generic;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public readonly struct Nothing;

            {{attributes}}
            {{declaration}}
         }
         """;
   }

   [Theory]
   [InlineData("<string, int>", "", "public partial class TestUnion;")]
   [InlineData("<string, int, bool>", "", "public partial class TestUnion;")]
   [InlineData("<string, int, bool, Guid>", "", "public partial struct TestUnion;")]
   [InlineData("<string, int, bool, Guid, char>", "", "public partial struct TestUnion;")]
   [InlineData("<string, int>", "(" + _BASE_SETTINGS + ")", "public partial class TestUnion;")]
   [InlineData("<string, int, bool, Guid, char>", "(T1Name = \"Text\", T2Name = \"Number\", T3Name = \"Flag\", T4Name = \"Id\", T5Name = \"Letter\", T1IsNullableReferenceType = true)", "public partial class TestUnion;")]
   [InlineData("<Nothing, int, string>", "(T1IsStateless = true, DefaultValueHandling = UnionDefaultValueHandling.MapToFirstMember)", "public partial struct TestUnion;")]
   [InlineData("<string, int>", "(UseSingleBackingField = true)", "public partial struct TestUnion;")]
   [InlineData("<string, List<int>>", "(SingleBackingFieldType = typeof(object))", "public partial class TestUnion;")]
   [InlineData("<TypeParamRef1, string>", "", "public partial struct TestUnion<T> where T : notnull;")]
   public void Should_generate_same_code_when_type_has_generic_UnionAttribute(string typeArguments, string arguments, string declaration)
   {
      var expected = GetGeneratedOutputsWithDiagnostics<AdHocUnionSourceGenerator>(CreateSource($"[AdHocUnion{typeArguments}{arguments}]", declaration), typeof(ComplexValueObjectAttribute).Assembly);
      var actual = GetGeneratedOutputsWithDiagnostics<AdHocUnionSourceGenerator>(CreateSource($"[Union{typeArguments}{arguments}]", declaration), typeof(ComplexValueObjectAttribute).Assembly);

      expected.GeneratorDiagnostics.Should().BeEmpty();
      actual.GeneratorDiagnostics.Should().BeEmpty();
      expected.Outputs.Should().ContainSingle();
      expected.Outputs.Keys.Single().Should().Contain("TestUnion").And.EndWith(".AdHocUnion.g.cs");
      actual.Outputs.Should().ContainSingle();
      actual.Outputs.Keys.Single().Should().Be(expected.Outputs.Keys.Single());
      actual.Outputs.Values.Single().Should().Be(expected.Outputs.Values.Single());
   }

   [Fact]
   public void Should_generate_same_code_when_type_has_non_generic_AdHocUnionAttribute()
   {
      var expected = GetGeneratedOutputs<AdHocUnionSourceGenerator>(CreateSource("[AdHocUnion<string, int>(T1Name = \"Text\")]"), typeof(ComplexValueObjectAttribute).Assembly);
      var actual = GetGeneratedOutputs<AdHocUnionSourceGenerator>(CreateSource("[AdHocUnion(typeof(string), typeof(int), T1Name = \"Text\")]"), typeof(ComplexValueObjectAttribute).Assembly);

      actual.Values.Single().Should().Be(expected.Values.Single());
   }

   [Fact]
   public void Should_apply_settings_when_type_has_generic_AdHocUnionAttribute()
   {
      var withDefaults = GetGeneratedOutputs<AdHocUnionSourceGenerator>(CreateSource("[AdHocUnion<string, int>]"), typeof(ComplexValueObjectAttribute).Assembly);
      var withSettings = GetGeneratedOutputs<AdHocUnionSourceGenerator>(CreateSource($"[AdHocUnion<string, int>({_BASE_SETTINGS}, T1Name = \"Text\")]"), typeof(ComplexValueObjectAttribute).Assembly);

      withDefaults.Values.Single().Should().Contain(" Map<").And.NotContain("SwitchPartially").And.Contain("implicit operator").And.Contain("IsString").And.Contain("public object Value");
      withSettings.Values.Single().Should().NotContain(" Map<").And.Contain("SwitchPartially").And.Contain("ctx").And.NotContain("implicit operator").And.Contain("IsText").And.NotContain("IsString").And.Contain("internal object Raw");
   }

   [Theory]
   [InlineData("[Union<string, int>, AdHocUnion<string, int>]")]
   [InlineData("[AdHocUnion<string, int>, Union<string, int>]")]
   [InlineData("[AdHocUnion<string, int>, Union<string, int, bool>]")]
   [InlineData("[AdHocUnion<string, int>, AdHocUnion<string, int, bool>]")]
   [InlineData("[AdHocUnion<string, int>, AdHocUnion(typeof(string), typeof(int))]")]
   [InlineData("[Union<string, int>, AdHocUnion(typeof(string), typeof(int))]")]
   [InlineData("[AdHocUnion<string, int>, RegularUnion]")]
   [InlineData("[AdHocUnion<string, int>, SmartEnum]")]
   public void Should_report_TTRESG063_and_generate_nothing_when_type_has_second_type_attribute(string attributes)
   {
      var result = GetGeneratedOutputsWithDiagnostics<AdHocUnionSourceGenerator>(CreateSource(attributes), typeof(ComplexValueObjectAttribute).Assembly);

      result.Outputs.Should().BeEmpty();
      result.GeneratorDiagnostics.Should().NotBeEmpty().And.OnlyContain(d => d.Id == "TTRESG063" && d.Severity == DiagnosticSeverity.Error);
   }

   [Fact]
   public void Should_report_TTRESG063_and_generate_nothing_when_both_ad_hoc_union_attributes_are_on_different_partial_declarations()
   {
      const string source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [AdHocUnion<string, int>]
            public partial class TestUnion;

            [Union<string, int>]
            public partial class TestUnion;
         }
         """;

      var result = GetGeneratedOutputsWithDiagnostics<AdHocUnionSourceGenerator>(source, typeof(ComplexValueObjectAttribute).Assembly);

      result.Outputs.Should().BeEmpty();
      result.GeneratorDiagnostics.Should().NotBeEmpty().And.OnlyContain(d => d.Id == "TTRESG063" && d.Severity == DiagnosticSeverity.Error);
   }
}
