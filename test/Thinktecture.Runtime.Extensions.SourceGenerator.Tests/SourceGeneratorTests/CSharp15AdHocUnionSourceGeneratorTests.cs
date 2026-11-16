using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Thinktecture.CodeAnalysis.AdHocUnions;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

// An ad hoc union with the attribute 'System.Runtime.CompilerServices.UnionAttribute' is a C# 15 union.
// For such a union the generator adds the property 'HasValue' and the methods 'TryGetValue'.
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
      }
      """;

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
   // Without the attribute nothing is generated.
   [InlineData("[AdHocUnion<string, int>] public partial struct TestUnion;", false, "")]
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

      outputs.Single().Value.Should().Contain("public bool HasValue =>").And.Contain("public bool TryGetValue(out int value)");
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

      initial.Should().NotContain("public bool HasValue =>").And.NotContain("public bool TryGetValue(");
      edited.Should().Contain("public bool HasValue =>").And.Contain("public bool TryGetValue(out int value)");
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
      return $$"""
         #nullable enable
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            {{declaration}}
         }
         """ + _TYPES + CSharp15Polyfills.Source;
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

      var references = AppDomain.CurrentDomain.GetAssemblies()
                                .Where(a => a.FullName?.Contains("Thinktecture") != true)
                                .Append(typeof(AdHocUnionSourceGenerator).Assembly)
                                .Append(typeof(AdHocUnionAttribute<,>).Assembly)
                                .Where(a => !a.IsDynamic)
                                .Distinct()
                                .Select(a => (MetadataReference)MetadataReference.CreateFromFile(a.Location));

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
