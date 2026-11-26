using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Thinktecture.CodeAnalysis.AdHocUnions;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

// An ad hoc union with the attribute 'System.Runtime.CompilerServices.UnionAttribute' is a C# 15 union.
// The user can write the attribute. Otherwise the generator adds it when the compilation supports C# 15 union types
// and the configuration fits a C# union, and it reports TTRESG086 when the configuration does not fit.
// For a C# 15 union the generator adds the property 'HasValue' and the methods 'TryGetValue'.
public class CSharp15AdHocUnionSourceGeneratorTests : SourceGeneratorTestsBase
{
   // The compiler looks for the constructors and the property 'Value' of a union type.
   // The input compilation of a generator test does not contain them, because they are generated.
   private static readonly string[] _INPUT_ERRORS =
   [
      "A union type must have at least one union creation member.",
      "A union member provider type must have an instance 'Value' property of type 'object?' or 'object'. The property must have a public get accessor."
   ];

   private const string _TYPES = """

      namespace Thinktecture.Tests
      {
         public interface IMarker;
         public sealed class Sealed : IMarker;
         public class Animal;
         public class Dog : Animal;
         public readonly struct Nothing;
         public sealed record Cat(string Name);
         public class BaseWithHasValue { public bool HasValue => true; }
         public class BaseWithTryGetValue { protected bool TryGetValue(out int value) { value = 0; return false; } }
         public class DerivedFromBaseWithHasValue : BaseWithHasValue;
         public class BaseWithProtectedHasValue { protected bool HasValue => true; }
         public class BaseWithGenericTryGetValue { public bool TryGetValue<T>(out T value) { value = default!; return false; } }
      }
      """;

   private const string _ATTRIBUTE_LINE = "[global::System.Runtime.CompilerServices.UnionAttribute]";
   private const string _EDITOR_BROWSABLE_LINE = "[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]";
   private const string _SUPPRESS_MESSAGE_LINE_START = "[global::System.Diagnostics.CodeAnalysis.SuppressMessage(";
   private const string _CSHARP_UNION_DIAGNOSTIC_ID = "TTRESG086";

   // A fixed part of the text of each obstacle of TTRESG086. Each part identifies its obstacle.
   private static readonly Dictionary<string, string> _OBSTACLE_TEXTS = new()
                                                                        {
                                                                           ["ConstructorAccessModifier"] = "'ConstructorAccessModifier' is '",
                                                                           ["ValueMemberName"] = "'ValueMemberName' is '",
                                                                           ["ValueMemberAccessModifier"] = "'ValueMemberAccessModifier' is '",
                                                                           ["SingleBackingFieldType"] = "'SingleBackingFieldType' is '",
                                                                           ["DuplicateMemberType"] = "the member type '",
                                                                           ["StatelessReferenceType"] = "' is 'true' for the reference type '",
                                                                           ["ConversionFromValue"] = "'ConversionFromValue' is '",
                                                                           ["PublicConstructor"] = "the public constructor with the parameter type '",
                                                                           ["HasValue"] = "the property 'HasValue' of '",
                                                                           ["TryGetValue"] = "the method 'TryGetValue(out ",
                                                                           ["UnionMemberProvider"] = "the type implements its nested interface 'IUnionMembers'",
                                                                           ["StatelessNullable"] = "' is 'true' for '",
                                                                           ["StatelessTypeParameter"] = "' is 'true' for the type parameter '"
                                                                        };

   public CSharp15AdHocUnionSourceGeneratorTests(ITestOutputHelper output)
      : base(output, 37_000)
   {
   }

   [Fact]
   public async Task Should_generate_HasValue_and_TryGetValue_when_struct_has_union_attribute_of_dotnet()
   {
      var outputs = GetGeneratedOutputs("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;");

      await VerifyAsync(outputs, "Thinktecture.Tests.TestUnion.AdHocUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_HasValue_and_TryGetValue_when_class_has_union_attribute_of_dotnet()
   {
      var outputs = GetGeneratedOutputs("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;");

      await VerifyAsync(outputs, "Thinktecture.Tests.TestUnion.AdHocUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_TryGetValue_with_underlying_type_when_member_is_nullable_struct()
   {
      var outputs = GetGeneratedOutputs("[AdHocUnion<int?, string>(T2IsNullableReferenceType = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;");

      await VerifyAsync(outputs, "Thinktecture.Tests.TestUnion.AdHocUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_HasValue_and_TryGetValue_when_default_maps_to_stateless_struct_member()
   {
      var outputs = GetGeneratedOutputs("[AdHocUnion<Nothing, int>(T1IsStateless = true, DefaultValueHandling = UnionDefaultValueHandling.MapToFirstMember)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;");

      await VerifyAsync(outputs, "Thinktecture.Tests.TestUnion.AdHocUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_HasValue_and_TryGetValue_when_union_uses_single_backing_field()
   {
      var outputs = GetGeneratedOutputs("[AdHocUnion<Nothing, int?, string>(T1IsStateless = true, UseSingleBackingField = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;");

      await VerifyAsync(outputs, "Thinktecture.Tests.TestUnion.AdHocUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_HasValue_and_TryGetValue_when_reference_types_share_backing_field()
   {
      var outputs = GetGeneratedOutputs("[AdHocUnion<string, Cat, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;");

      await VerifyAsync(outputs, "Thinktecture.Tests.TestUnion.AdHocUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_TryGetValue_only_for_distinct_member_type_when_member_types_overlap()
   {
      var outputs = GetGeneratedOutputs("[AdHocUnion<IFormattable, int, string>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;");

      await VerifyAsync(outputs, "Thinktecture.Tests.TestUnion.AdHocUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_only_HasValue_when_union_has_type_parameter_member()
   {
      var outputs = GetGeneratedOutputs("[AdHocUnion<TypeParamRef1, string>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion<T>;");

      await VerifyAsync(outputs, "Thinktecture.Tests.TestUnion`1.AdHocUnion.g.cs");
   }

   // The columns are: declaration, whether 'HasValue' is generated, parameter types of the generated 'TryGetValue' methods.
   [Theory]
   // Without a written attribute the generator adds the attribute.
   [InlineData("[AdHocUnion<string, int>] public partial struct TestUnion;", true, "string|int")]
   // Kinds of declarations.
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public ref partial struct TestUnion;", true, "string|int")]
   [InlineData("[AdHocUnion<string, int>] public partial struct TestUnion; [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "string|int")]
   [InlineData("[AdHocUnion(typeof(string), typeof(int))] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "string|int")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion<T>;", true, "string|int")]
   [InlineData("[AdHocUnion<int, long, Guid, DateTime, decimal>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "int|long|global::System.Guid|global::System.DateTime|decimal")]
   [InlineData("[AdHocUnion<int[], string, (int, string)>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "int[]|string|(int, string)")]
   [InlineData("[AdHocUnion<string, int>(SwitchMethods = SwitchMapMethodsGeneration.None, MapMethods = SwitchMapMethodsGeneration.None, SkipToString = true, SkipEqualityComparison = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "string|int")]
   [InlineData("[AdHocUnion<Guid?, string>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "global::System.Guid|string")]
   // Storage.
   [InlineData("[AdHocUnion<string, int>(UseSingleBackingField = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "string|int")]
   [InlineData("[AdHocUnion<string, int>(SingleBackingFieldType = typeof(IComparable))] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "string|int")]
   // Stateless members. A stateless reference type and a stateless 'Nullable<T>' have the value null.
   [InlineData("[AdHocUnion<Nothing, int>(T1IsStateless = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "global::Thinktecture.Tests.Nothing|int")]
   [InlineData("[AdHocUnion<Nothing, int>(T1IsStateless = true, UseSingleBackingField = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "global::Thinktecture.Tests.Nothing|int")]
   [InlineData("[AdHocUnion<Cat, int>(T1IsStateless = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "int")]
   [InlineData("[AdHocUnion<long?, int>(T1IsStateless = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "int")]
   // The same case type twice.
   [InlineData("[AdHocUnion<int, int?>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "")]
   [InlineData("[AdHocUnion<int, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "")]
   [InlineData("[AdHocUnion<string, string>(T1IsNullableReferenceType = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "")]
   // Member types that can hold the same value.
   [InlineData("[AdHocUnion<object, string>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", true, "")]
   [InlineData("[AdHocUnion<Animal, Dog, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", true, "int")]
   [InlineData("[AdHocUnion<IMarker, Sealed>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", true, "")]
   [InlineData("[AdHocUnion<IMarker, Cat, Animal>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", true, "global::Thinktecture.Tests.Cat")]
   [InlineData("[AdHocUnion<int?, IFormattable>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", true, "")]
   [InlineData("[AdHocUnion<DayOfWeek, Enum>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", true, "")]
   [InlineData("[AdHocUnion<DayOfWeek, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "global::System.DayOfWeek|int")]
   [InlineData("[AdHocUnion<string[], object[]>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", true, "")]
   [InlineData("[AdHocUnion<Action<object>, Action<string>>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", true, "")]
   [InlineData("[AdHocUnion<Func<int>, Func<object>>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", true, "global::System.Func<int>|global::System.Func<object>")]
   // The generator treats arrays of different element types as distinct, although the runtime converts some of them.
   [InlineData("[AdHocUnion<int[], uint[]>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", true, "int[]|uint[]")]
   // A type parameter can be every type at run time.
   [InlineData("[AdHocUnion<TypeParamRef1, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion<T> where T : struct;", true, "")]
   [InlineData("[AdHocUnion<TypeParamRef1, int>(T1IsStateless = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion<T> where T : struct;", true, "")]
   [InlineData("[AdHocUnion<System.Collections.Generic.List<TypeParamRef1>, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion<T>;", true, "")]
   [InlineData("[AdHocUnion<TypeParamRef1, int>(T1IsStateless = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion<T>;", true, "")]
   // Configurations that TTRESG085 reports. The generated code must compile.
   [InlineData("[AdHocUnion<string, int>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private, ValueMemberName = \"Raw\", ValueMemberAccessModifier = AccessModifier.Private)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", true, "string|int")]
   // A member that the user declares or inherits takes precedence.
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion { public bool HasValue => true; }", false, "string|int")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion { public const int HasValue = 1; }", false, "string|int")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion { public bool TryGetValue(out int value) { value = 0; return false; } }", true, "")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion { public void TryGetValue() { } }", true, "")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion : BaseWithHasValue;", false, "string|int")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion : DerivedFromBaseWithHasValue;", false, "string|int")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion : BaseWithTryGetValue;", true, "")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct HasValue;", false, "string|int")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TryGetValue;", true, "")]
   // A value property with the name of a generated member.
   [InlineData("[AdHocUnion<string, int>(ValueMemberName = \"HasValue\")] [System.Runtime.CompilerServices.Union] public partial struct TestUnion { public object Value => this; }", false, "string|int")]
   [InlineData("[AdHocUnion<string, int>(ValueMemberName = \"TryGetValue\")] [System.Runtime.CompilerServices.Union] public partial struct TestUnion { public object Value => this; }", true, "")]
   public void Should_generate_HasValue_and_TryGetValue_only_when_declaration_allows_them(
      string declaration,
      bool expectHasValue,
      string expectedTryGetValueTypes)
   {
      var code = GetGeneratedOutputs(declaration).Single().Value;

      Regex.IsMatch(code, @"public bool HasValue =>").Should().Be(expectHasValue);

      var tryGetValueTypes = Regex.Matches(code, @"public bool TryGetValue\((?:\[[^\]]+\] )?out (.+) value\)").Select(m => m.Groups[1].Value);
      String.Join("|", tryGetValueTypes).Should().Be(expectedTryGetValueTypes);
   }

   [Fact]
   public void Should_regenerate_when_union_attribute_of_dotnet_is_added()
   {
      var outputs = GetGeneratedOutputsAfterEdit<AdHocUnionSourceGenerator>(
         CreateSource("[AdHocUnion<string, int>] public partial struct TestUnion;"),
         CreateSource("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;"),
         "TestUnion",
         typeof(AdHocUnionAttribute<,>).Assembly);

      outputs.Single().Value.Should().Contain("public bool HasValue =>").And.Contain("public bool TryGetValue(out int value)").And.NotContain(_ATTRIBUTE_LINE);
   }

   [Fact]
   public void Should_regenerate_when_member_named_TryGetValue_is_added()
   {
      var outputs = GetGeneratedOutputsAfterEdit<AdHocUnionSourceGenerator>(
         CreateSource("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;"),
         CreateSource("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion { public bool TryGetValue(out int value) { value = 0; return false; } }"),
         "TestUnion",
         typeof(AdHocUnionAttribute<,>).Assembly);

      outputs.Single().Value.Should().Contain("public bool HasValue =>").And.NotContain("public bool TryGetValue(");
   }

   [Fact]
   public void Should_regenerate_when_union_attribute_of_dotnet_is_added_in_another_file()
   {
      var unionSource = CreateSource("[AdHocUnion<string, int>] public partial struct TestUnion;");

      var (initial, edited) = GetGeneratedCodeBeforeAndAfterEditOfOtherFile(
         unionSource,
         "namespace Thinktecture.Tests { public partial struct TestUnion; }",
         "namespace Thinktecture.Tests { [System.Runtime.CompilerServices.Union] public partial struct TestUnion; }");

      initial.Should().Contain(_ATTRIBUTE_LINE).And.Contain("public bool HasValue =>").And.Contain("public bool TryGetValue(out int value)");
      edited.Should().NotContain(_ATTRIBUTE_LINE).And.Contain("public bool HasValue =>").And.Contain("public bool TryGetValue(out int value)");
   }

   [Fact]
   public void Should_regenerate_when_member_named_HasValue_is_added_in_another_file()
   {
      var unionSource = CreateSource("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;");

      var (initial, edited) = GetGeneratedCodeBeforeAndAfterEditOfOtherFile(
         unionSource,
         "namespace Thinktecture.Tests { public partial struct TestUnion; }",
         "namespace Thinktecture.Tests { public partial struct TestUnion { public bool HasValue => true; } }");

      initial.Should().Contain("public bool HasValue =>").And.Contain("public bool TryGetValue(out int value)");
      edited.Should().NotContain("public bool HasValue =>").And.Contain("public bool TryGetValue(out int value)");
   }

   private static string CreateSource(string declaration)
   {
      return CreateSourceWithoutPolyfills(declaration) + CSharp15Polyfills.Source;
   }

   private static string CreateSourceWithoutPolyfills(string declaration)
   {
      return $$"""
         #nullable enable
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            {{declaration}}
         }
         """ + _TYPES;
   }

   // A source without a written attribute has no input errors of the compiler, therefore the run expects none.
   private static GeneratorResult RunWithoutWrittenAttribute(
      string declaration,
      LanguageVersion? languageVersion = null,
      bool withPolyfills = true,
      params MetadataReference[] furtherReferences)
   {
      var source = withPolyfills ? CreateSource(declaration) : CreateSourceWithoutPolyfills(declaration);

      return GetGeneratedOutputsWithDiagnostics<AdHocUnionSourceGenerator>([("TestUnion.cs", source)], furtherReferences, languageVersion);
   }

   private static Diagnostic[] GetCSharpUnionDiagnostics(GeneratorResult result)
   {
      return result.GeneratorDiagnostics.Where(d => d.Id == _CSHARP_UNION_DIAGNOSTIC_ID).ToArray();
   }

   private static void AssertIsCSharpUnion(GeneratorResult result)
   {
      var code = result.Outputs.Values.Should().ContainSingle().Which;

      code.Should().Contain(_ATTRIBUTE_LINE).And.Contain("public bool HasValue =>");
      GetCSharpUnionDiagnostics(result).Should().BeEmpty();
   }

   private static void AssertIsNoCSharpUnion(GeneratorResult result)
   {
      var code = result.Outputs.Values.Should().ContainSingle().Which;

      code.Should().NotContain(_ATTRIBUTE_LINE).And.NotContain("public bool HasValue =>");
   }

   private static void AssertObstacles(GeneratorResult result, params string[] obstacleNames)
   {
      AssertIsNoCSharpUnion(result);

      var message = GetCSharpUnionDiagnostics(result).Should().ContainSingle().Which.GetMessage();

      foreach (var obstacleName in obstacleNames)
      {
         message.Should().Contain(_OBSTACLE_TEXTS[obstacleName]);
      }

      // The obstacle texts are joined by "; ".
      (message.Split("; ").Length).Should().Be(obstacleNames.Length);
   }

   [Theory]
   [InlineData("[AdHocUnion<string, int>] public partial struct TestUnion;")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion;")]
   public void Should_emit_union_attribute_directly_before_type_header_when_union_fits(string declaration)
   {
      var result = RunWithoutWrittenAttribute(declaration);

      GetCSharpUnionDiagnostics(result).Should().BeEmpty();

      var code = result.Outputs.Values.Should().ContainSingle().Which.Replace("\r\n", "\n");
      code.Should().Contain("   " + _ATTRIBUTE_LINE + "\n   " + _SUPPRESS_MESSAGE_LINE_START);

      var lines = code.Split('\n');
      var hasValueCount = 0;
      var tryGetValueCount = 0;

      for (var i = 1; i < lines.Length; i++)
      {
         var line = lines[i].TrimStart();

         if (line.StartsWith("public bool HasValue", StringComparison.Ordinal))
         {
            hasValueCount++;
            lines[i - 1].Should().Be("      " + _EDITOR_BROWSABLE_LINE);
         }
         else if (line.StartsWith("public bool TryGetValue(", StringComparison.Ordinal))
         {
            tryGetValueCount++;
            lines[i - 1].Should().Be("      " + _EDITOR_BROWSABLE_LINE);
         }
      }

      hasValueCount.Should().Be(1);
      tryGetValueCount.Should().Be(2);
   }

   // The columns are: declaration, names of the expected obstacles separated by '|' (empty when the union fits).
   [Theory]
   // Unions that fit.
   [InlineData("[AdHocUnion<string, int>] public partial struct TestUnion;", "")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion;", "")]
   [InlineData("[AdHocUnion<string, int>] public ref partial struct TestUnion;", "")]
   [InlineData("[AdHocUnion<TypeParamRef1, string>] public partial struct TestUnion<T>;", "")]
   [InlineData("[AdHocUnion(typeof(string), typeof(int))] public partial struct TestUnion;", "")]
   [InlineData("[Union<string, int>] public partial struct TestUnion;", "")]
   [InlineData("public partial class Outer { [AdHocUnion<string, int>] public partial struct TestUnion; }", "")]
   [InlineData("[AdHocUnion<IFormattable, string>] public partial class TestUnion;", "")]
   [InlineData("[AdHocUnion<object, int>] public partial class TestUnion;", "")]
   [InlineData("[AdHocUnion<Nothing, int>(T1IsStateless = true)] public partial struct TestUnion;", "")]
   [InlineData("[AdHocUnion<TypeParamRef1, int>(T1IsStateless = true)] public partial struct TestUnion<T> where T : struct;", "")]
   // One row per obstacle.
   [InlineData("[AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)] public partial class TestUnion;", "ConstructorAccessModifier")]
   [InlineData("[AdHocUnion<int, string>(ValueMemberName = \"Raw\")] public partial class TestUnion;", "ValueMemberName")]
   [InlineData("[AdHocUnion<int, string>(ValueMemberAccessModifier = AccessModifier.Internal)] public partial class TestUnion;", "ValueMemberAccessModifier")]
   [InlineData("[AdHocUnion<int, string>(SingleBackingFieldType = typeof(IComparable))] public partial class TestUnion;", "SingleBackingFieldType")]
   [InlineData("[AdHocUnion<string, string>(T1Name = \"Text\", T2Name = \"Other\")] public partial class TestUnion;", "DuplicateMemberType")]
   [InlineData("[AdHocUnion<int, Version>(T2IsStateless = true)] public partial class TestUnion;", "StatelessReferenceType")]
   [InlineData("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.Explicit)] public partial class TestUnion;", "ConversionFromValue")]
   [InlineData("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)] public partial class TestUnion;", "ConversionFromValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public TestUnion(Guid id) { } }", "PublicConstructor")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public bool HasValue => true; }", "HasValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public bool TryGetValue(out int value) { value = 0; return false; } }", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion : TestUnion.IUnionMembers { public interface IUnionMembers; }", "UnionMemberProvider")]
   [InlineData("[AdHocUnion<long?, int>(T1IsStateless = true)] public partial struct TestUnion;", "StatelessNullable")]
   [InlineData("[AdHocUnion<TypeParamRef1, int>(T1IsStateless = true)] public partial struct TestUnion<T>;", "StatelessTypeParameter")]
   // The value property is renamed, also when the type declares a member 'Value'.
   [InlineData("[AdHocUnion<int, string>(ValueMemberName = \"Raw\")] public partial class TestUnion { public object Value => this; }", "ValueMemberName")]
   [InlineData("[AdHocUnion<int, string>(ValueMemberName = \"Raw\", ValueMemberAccessModifier = AccessModifier.Internal)] public partial class TestUnion;", "ValueMemberName|ValueMemberAccessModifier")]
   // Stateless type parameters.
   [InlineData("[AdHocUnion<TypeParamRef1, int>(T1IsStateless = true)] public partial struct TestUnion<T> where T : class;", "StatelessReferenceType")]
   // Constructors that the compiler takes as creation members.
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public TestUnion(in Guid id) { } }", "PublicConstructor")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public TestUnion(params Guid[] ids) { } }", "PublicConstructor")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public TestUnion(Guid id, int x = 0) { } }", "")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { protected internal TestUnion(Guid id) { } }", "")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { internal TestUnion(Guid id) { } }", "")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public TestUnion(ref Guid id) { } }", "")]
   // Measured with the C# 15 compiler: a 'ref readonly' parameter adds no case type, unlike an 'in' parameter.
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public TestUnion(ref readonly Guid id) { } }", "")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public static TestUnion Create(Guid id) => null!; }", "")]
   // Members that the compiler reads or calls for patterns.
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion : BaseWithHasValue;", "HasValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public bool TryGetValue(out Guid value) { value = default; return false; } }", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public bool TryGetValue(out object value) { value = 0; return false; } }", "TryGetValue")]
   [InlineData("public class BaseWithPublicTryGetValue { public bool TryGetValue(out int value) { value = 0; return false; } } [AdHocUnion<string, int>] public partial class TestUnion : BaseWithPublicTryGetValue;", "TryGetValue")]
   // An override is listed once, with the declaring type of the overridden method.
   [InlineData("public class BaseWithVirtualTryGetValue { public virtual bool TryGetValue(out int value) { value = 0; return false; } } [AdHocUnion<string, int>] public partial class TestUnion : BaseWithVirtualTryGetValue { public override bool TryGetValue(out int value) { value = 1; return true; } }", "TryGetValue")]
   // A union member provider counts only when it is nested in the union type.
   [InlineData("public class UnionMembersBase : UnionMembersBase.IUnionMembers { public interface IUnionMembers; } [AdHocUnion<string, int>] public partial class TestUnion : UnionMembersBase;", "")]
   public void Should_emit_union_attribute_only_when_union_fits(string declaration, string expectedObstacles)
   {
      var result = RunWithoutWrittenAttribute(declaration);

      if (expectedObstacles.Length == 0)
      {
         AssertIsCSharpUnion(result);
      }
      else
      {
         AssertObstacles(result, expectedObstacles.Split('|'));
      }
   }

   // The columns are: declaration, whether the project compiles as C# 14, whether the source contains the support types of C# 15.
   [Theory]
   [InlineData("[AdHocUnion<string, int>(SkipCSharpUnion = true)] public partial struct TestUnion;", false, true)]
   [InlineData("[AdHocUnion<int, string>(SkipCSharpUnion = true, ConstructorAccessModifier = UnionConstructorAccessModifier.Private)] public partial class TestUnion;", false, true)]
   [InlineData("[AdHocUnion<string, int>] public partial struct TestUnion;", true, true)]
   [InlineData("[AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)] public partial class TestUnion;", true, true)]
   [InlineData("[AdHocUnion<string, int>] public partial struct TestUnion;", false, false)]
   [InlineData("[AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)] public partial class TestUnion;", false, false)]
   public void Should_emit_nothing_when_union_is_no_automatic_candidate(string declaration, bool csharp14, bool withPolyfills)
   {
      var result = RunWithoutWrittenAttribute(declaration, csharp14 ? LanguageVersion.CSharp14 : null, withPolyfills);

      AssertIsNoCSharpUnion(result);
      GetCSharpUnionDiagnostics(result).Should().BeEmpty();
   }

   // The columns are: a declaration with a member that has no shape that the C# compiler uses, the name of the generated member that this member suppresses.
   [Theory]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public readonly bool HasValue; }", "HasValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { internal bool HasValue => true; }", "HasValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public static bool HasValue => true; }", "HasValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public int HasValue => 1; }", "HasValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public bool HasValue() => true; }", "HasValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion : BaseWithProtectedHasValue;", "HasValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public void TryGetValue(out int value) { value = 0; } }", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { internal bool TryGetValue(out int value) { value = 0; return false; } }", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public static bool TryGetValue(out int value) { value = 0; return false; } }", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public bool TryGetValue(string key, out int value) { value = 0; return false; } }", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public bool TryGetValue<T>(out T value) { value = default!; return false; } }", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public bool TryGetValue(ref int value) => false; }", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion : BaseWithTryGetValue;", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion : BaseWithGenericTryGetValue;", "TryGetValue")]
   public void Should_emit_union_attribute_without_generated_member_when_user_member_has_ignored_shape(string declaration, string suppressedMember)
   {
      var result = RunWithoutWrittenAttribute(declaration);

      var code = result.Outputs.Values.Should().ContainSingle().Which;
      code.Should().Contain(_ATTRIBUTE_LINE);
      GetCSharpUnionDiagnostics(result).Should().BeEmpty();

      code.Should().NotContain(suppressedMember == "HasValue" ? "public bool HasValue =>" : "public bool TryGetValue(");
   }

   [Theory]
   [InlineData("same declaration")]
   [InlineData("second partial declaration")]
   [InlineData("second tree")]
   public void Should_not_emit_union_attribute_when_attribute_is_written(string place)
   {
      string code;

      switch (place)
      {
         case "same declaration":
            // The helper asserts that the generator reports no error, therefore also no TTRESG086.
            code = GetGeneratedOutputs("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;").Values.Should().ContainSingle().Which;
            break;

         case "second partial declaration":
            code = GetGeneratedOutputs("[AdHocUnion<string, int>] public partial struct TestUnion; [System.Runtime.CompilerServices.Union] public partial struct TestUnion;").Values.Should().ContainSingle().Which;
            break;

         default:
            var result = GetGeneratedOutputsWithDiagnostics<AdHocUnionSourceGenerator>(
               [
                  ("Union.cs", CreateSource("[AdHocUnion<string, int>] public partial struct TestUnion;")),
                  ("Union.designer.cs", "namespace Thinktecture.Tests { [System.Runtime.CompilerServices.Union] public partial struct TestUnion; }")
               ],
               [],
               expectedCompilerErrors: _INPUT_ERRORS);

            GetCSharpUnionDiagnostics(result).Should().BeEmpty();
            code = result.Outputs.Values.Should().ContainSingle().Which;
            break;
      }

      code.Should().NotContain(_ATTRIBUTE_LINE).And.Contain("public bool HasValue =>");
   }

   // The columns are: the source of the base class in a referenced assembly, the name of the expected obstacle.
   [Theory]
   [InlineData("public class MetaBase { public bool HasValue => false; }", "HasValue")]
   [InlineData("public class MetaBase { public bool TryGetValue(out int value) { value = 0; return false; } }", "TryGetValue")]
   public void Should_report_obstacle_when_base_class_of_referenced_assembly_has_union_pattern_member(string baseClassSource, string obstacle)
   {
      var library = CSharpCompilation.Create("MetaBaseLibrary",
                                             [CSharpSyntaxTree.ParseText(baseClassSource, cancellationToken: TestContext.Current.CancellationToken)],
                                             TestReferenceAssemblies.Framework,
                                             new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
                                     .ToMetadataReference();

      var result = RunWithoutWrittenAttribute("[AdHocUnion<string, int>] public partial class TestUnion : MetaBase;", furtherReferences: [library]);

      AssertObstacles(result, obstacle);
   }

   public static TheoryData<string, string> SharedObstacleRows()
   {
      var data = new TheoryData<string, string>();

      foreach (var (declaration, obstacle) in CSharpUnionObstacleRows.Rows)
      {
         data.Add(declaration, obstacle);
      }

      return data;
   }

   // The rows are shared with the tests of TTRESG085 of the analyzer, so that both diagnostics cover the same configurations.
   [Theory]
   [MemberData(nameof(SharedObstacleRows))]
   public void Should_report_obstacle_for_each_shared_row(string declaration, string obstacle)
   {
      var result = RunWithoutWrittenAttribute(String.Format(declaration, String.Empty, "TestUnion"));

      GetCSharpUnionDiagnostics(result).Should().ContainSingle().Which.GetMessage().Should().Contain(_OBSTACLE_TEXTS[obstacle]);
   }

   // The diagnostic must not be configurable, so that 'SkipCSharpUnion' is the only opt-out ('NoWarn', '.editorconfig' and '#pragma' do not apply).
   [Fact]
   public void Should_report_error_that_is_not_configurable_when_union_has_obstacle()
   {
      var result = RunWithoutWrittenAttribute("[AdHocUnion<string, string>] public partial class TestUnion;");

      var descriptor = GetCSharpUnionDiagnostics(result).Should().ContainSingle().Which.Descriptor;

      descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
      descriptor.DefaultSeverity.Should().Be(DiagnosticSeverity.Error);
      descriptor.IsEnabledByDefault.Should().BeTrue();
   }

   // The complete message pins its frame, the one-based member index and the display form of the types.
   // The columns are: declaration, expected message.
   [Theory]
   [InlineData("public class TryGetValueBase { public bool TryGetValue(out int value) { value = 0; return false; } } [AdHocUnion<int, Version>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private, SingleBackingFieldType = typeof(IComparable), T2IsStateless = true)] public partial class TestUnion : TryGetValueBase;",
               "The ad hoc union 'TestUnion' cannot become a C# union: 'ConstructorAccessModifier' is 'Private' (a C# union needs public constructors); 'SingleBackingFieldType' is 'IComparable' (the property 'Value' of a C# union has the type 'object'); 'T2IsStateless' is 'true' for the reference type 'Version' (its value is always 'null'); the method 'TryGetValue(out int)' of 'TryGetValueBase' has the shape that the C# compiler calls for patterns. Change the configuration or set 'SkipCSharpUnion = true'.")]
   [InlineData("[AdHocUnion<int, long?>(T2IsStateless = true)] public partial class TestUnion : BaseWithHasValue;",
               "The ad hoc union 'TestUnion' cannot become a C# union: the property 'HasValue' of 'BaseWithHasValue' is read by the C# compiler for patterns; 'T2IsStateless' is 'true' for 'long?' (its value is always 'null'). Change the configuration or set 'SkipCSharpUnion = true'.")]
   public void Should_report_complete_message_when_union_has_several_obstacles(string declaration, string expectedMessage)
   {
      var result = RunWithoutWrittenAttribute(declaration);

      GetCSharpUnionDiagnostics(result).Should().ContainSingle().Which.GetMessage().Should().Be(expectedMessage);
   }

   [Fact]
   public void Should_report_both_diagnostics_when_generic_union_without_type_param_ref_has_obstacle()
   {
      var result = RunWithoutWrittenAttribute("[AdHocUnion<string, int>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)] public partial struct TestUnion<T>;");

      result.GeneratorDiagnostics.Where(d => d.Id == "TTRESG107").Should().ContainSingle();
      GetCSharpUnionDiagnostics(result).Should().ContainSingle();
   }

   [Fact]
   public void Should_regenerate_when_SkipCSharpUnion_is_added()
   {
      var outputs = GetGeneratedOutputsAfterEdit<AdHocUnionSourceGenerator>(
         CreateSource("[AdHocUnion<string, int>] public partial struct TestUnion;"),
         CreateSource("[AdHocUnion<string, int>(SkipCSharpUnion = true)] public partial struct TestUnion;"),
         "TestUnion",
         typeof(AdHocUnionAttribute<,>).Assembly);

      outputs.Single().Value.Should().NotContain(_ATTRIBUTE_LINE);
   }

   // The reverse edit of the test above. It fails with a generator that never emits the attribute, which the test above cannot detect.
   [Fact]
   public void Should_regenerate_when_SkipCSharpUnion_is_removed()
   {
      var outputs = GetGeneratedOutputsAfterEdit<AdHocUnionSourceGenerator>(
         CreateSource("[AdHocUnion<string, int>(SkipCSharpUnion = true)] public partial struct TestUnion;"),
         CreateSource("[AdHocUnion<string, int>] public partial struct TestUnion;"),
         "TestUnion",
         typeof(AdHocUnionAttribute<,>).Assembly);

      outputs.Single().Value.Should().Contain(_ATTRIBUTE_LINE).And.Contain("public bool HasValue =>");
   }

   private static System.Collections.Generic.Dictionary<string, string> GetGeneratedOutputs(string declaration)
   {
      return GetGeneratedOutputs<AdHocUnionSourceGenerator>(CreateSource(declaration), [typeof(AdHocUnionAttribute<,>).Assembly], _INPUT_ERRORS);
   }

   /// <summary>
   /// Runs the generator twice on the same driver. The compilation has two syntax trees. Only the second tree changes
   /// between the runs, the tree with the Thinktecture attribute stays the same instance. This is the case of a user
   /// who edits another file of a partial type.
   /// </summary>
   private static (string Initial, string Edited) GetGeneratedCodeBeforeAndAfterEditOfOtherFile(
      string unionSource,
      string initialOtherSource,
      string editedOtherSource)
   {
      var unionTree = CSharpSyntaxTree.ParseText(unionSource, path: "Union.cs");
      var initialOtherTree = CSharpSyntaxTree.ParseText(initialOtherSource, path: "Other.cs");
      var editedOtherTree = CSharpSyntaxTree.ParseText(editedOtherSource, path: "Other.cs");

      var references = TestReferenceAssemblies.With([typeof(AdHocUnionSourceGenerator).Assembly, typeof(AdHocUnionAttribute<,>).Assembly]);

      var compilation = CSharpCompilation.Create("SourceGeneratorTests",
                                                 [unionTree, initialOtherTree],
                                                 references,
                                                 new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

      GeneratorDriver driver = CSharpGeneratorDriver.Create(new AdHocUnionSourceGenerator());
      driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var initialOutput, out _);

      var editedCompilation = compilation.ReplaceSyntaxTree(initialOtherTree, editedOtherTree);
      driver.RunGeneratorsAndUpdateCompilation(editedCompilation, out var editedOutput, out _);

      return (GetGeneratedCode(initialOutput), GetGeneratedCode(editedOutput));

      static string GetGeneratedCode(Compilation output)
      {
         return output.SyntaxTrees.Single(t => t.FilePath.Contains("TestUnion.AdHocUnion")).ToString();
      }
   }

   // The source of this test uses the generic UnionAttribute on purpose.
   [Fact]
   public void Should_generate_same_code_when_union_of_dotnet_has_generic_UnionAttribute()
   {
      var expected = GetGeneratedOutputs("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;");
      var actual = GetGeneratedOutputs("[Union<string, int>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;");

      expected.Should().ContainSingle().Which.Value.Should().Contain("public bool HasValue").And.Contain("TryGetValue(");
      actual.Should().Equal(expected);
   }
}
