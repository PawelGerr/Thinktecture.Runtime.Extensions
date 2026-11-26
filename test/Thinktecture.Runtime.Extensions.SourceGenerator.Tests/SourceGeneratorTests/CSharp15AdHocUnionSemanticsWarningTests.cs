using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Thinktecture.CodeAnalysis.AdHocUnions;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

// An ad hoc union with a written attribute 'System.Runtime.CompilerServices.UnionAttribute' is a C# 15 union.
// The generator reports warning TTRESG112 when the union compiles, but the C# compiler treats it differently from its generated members.
// The keys of '_DIFFERENCE_TEXTS' and the test rows use the names that the comments in 'AdHocUnionSourceGenerator.FindCSharpUnionSemanticDifferences' give to the differences.
public class CSharp15AdHocUnionSemanticsWarningTests
{
   private const string _DIAGNOSTIC_ID = "TTRESG112";

   private const string _TYPES = """

      namespace Thinktecture.Tests
      {
         public class BaseWithHasValue { public bool HasValue => true; }
         public class BaseWithProtectedHasValue { protected bool HasValue => true; }
         public class BaseWithTryGetValue { public bool TryGetValue(out int value) { value = 0; return false; } }
         public class BaseWithVirtualTryGetValue { public virtual bool TryGetValue(out int value) { value = 0; return false; } }
         public class BaseWithGenericTryGetValue { public bool TryGetValue<T>(out T value) { value = default!; return false; } }
      }
      """;

   // A fixed part of the text of each difference. Each part identifies its difference.
   private static readonly Dictionary<string, string> _DIFFERENCE_TEXTS = new()
                                                                          {
                                                                             ["ConversionFromValue"] = "'ConversionFromValue' is '",
                                                                             ["PublicConstructor"] = "the public constructor with the parameter type '",
                                                                             ["HasValue"] = "the property 'HasValue' of '",
                                                                             ["TryGetValue"] = "the method 'TryGetValue(out ",
                                                                             ["UnionMemberProvider"] = "the type implements its nested interface 'IUnionMembers'",
                                                                             ["StatelessNullable"] = "' is 'true' for '",
                                                                             ["StatelessTypeParameter"] = "' is 'true' for the type parameter '"
                                                                          };

   // The columns are: declaration, the expected differences separated by '|' (empty: no warning).
   [Theory]
   [InlineData("[AdHocUnion<int, string>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", "")]
   [InlineData("[AdHocUnion<int, string>] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", "")]
   // ConversionFromValue. The first row uses the generic 'UnionAttribute<T1, T2>', which also marks an ad hoc union.
   [InlineData("[Union<int, string>(ConversionFromValue = ConversionOperatorsGeneration.Explicit)] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", "ConversionFromValue")]
   [InlineData("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", "ConversionFromValue")]
   [InlineData("[AdHocUnion(typeof(int), typeof(string), ConversionFromValue = ConversionOperatorsGeneration.None)] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", "ConversionFromValue")]
   // PublicConstructor: a public constructor with one parameter that is passed by value, with 'in', or as 'params'.
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public TestUnion(Guid id) { } }", "PublicConstructor")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public TestUnion(in Guid id) { } }", "PublicConstructor")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public TestUnion(params Guid[] ids) { } }", "PublicConstructor")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public TestUnion(ref Guid id) { } }", "")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public TestUnion(ref readonly Guid id) { } }", "")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { internal TestUnion(Guid id) { } }", "")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public TestUnion(Guid id, int x = 0) { } }", "")]
   // HasValue: a public instance property 'HasValue' of type 'bool', declared or inherited.
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public bool HasValue => true; }", "HasValue")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion : BaseWithHasValue;", "HasValue")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion : BaseWithProtectedHasValue;", "")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public int HasValue => 1; }", "")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public static bool HasValue => true; }", "")]
   // TryGetValue: a public, non-static, non-generic method 'TryGetValue' that returns 'bool' and has one 'out' parameter of any type.
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public bool TryGetValue(out int value) { value = 0; return false; } }", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public bool TryGetValue(out Guid value) { value = default; return false; } }", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion : BaseWithTryGetValue;", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion : BaseWithVirtualTryGetValue { public override bool TryGetValue(out int value) { value = 1; return true; } }", "TryGetValue")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion : BaseWithGenericTryGetValue;", "")]
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public bool TryGetValue(string key, out int value) { value = 0; return false; } }", "")]
   // UnionMemberProvider: with a union member provider the compiler takes all members from the provider, therefore ConversionFromValue, PublicConstructor, HasValue and TryGetValue are not listed.
   [InlineData("[AdHocUnion<string, int>] [System.Runtime.CompilerServices.Union] public partial class TestUnion : TestUnion.IUnionMembers { public interface IUnionMembers; }", "UnionMemberProvider")]
   [InlineData("[AdHocUnion<string, int>(ConversionFromValue = ConversionOperatorsGeneration.None)] [System.Runtime.CompilerServices.Union] public partial class TestUnion : TestUnion.IUnionMembers { public interface IUnionMembers; public TestUnion(Guid id) { } public bool HasValue => true; public bool TryGetValue(out int value) { value = 0; return false; } }", "UnionMemberProvider")]
   [InlineData("[AdHocUnion<long?, int>(T1IsStateless = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion : TestUnion.IUnionMembers { public interface IUnionMembers; }", "UnionMemberProvider|StatelessNullable")]
   // A non-public interface 'IUnionMembers' is no union member provider, therefore ConversionFromValue is listed.
   [InlineData("[AdHocUnion<string, int>(ConversionFromValue = ConversionOperatorsGeneration.None)] [System.Runtime.CompilerServices.Union] public partial class TestUnion : TestUnion.IUnionMembers { internal interface IUnionMembers; }", "ConversionFromValue")]
   // StatelessNullable and StatelessTypeParameter
   [InlineData("[AdHocUnion<long?, int>(T1IsStateless = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion;", "StatelessNullable")]
   [InlineData("[AdHocUnion<TypeParamRef1, int>(T1IsStateless = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion<T>;", "StatelessTypeParameter")]
   [InlineData("[AdHocUnion<TypeParamRef1, int>(T1IsStateless = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion<T> where T : struct;", "")]
   [InlineData("[AdHocUnion<TypeParamRef1, int>(T1IsStateless = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion<T> where T : class;", "")]
   [InlineData("[AdHocUnion<TypeParamRef1, int>(T1IsStateless = true)] [System.Runtime.CompilerServices.Union] public partial struct TestUnion<T> where T : notnull;", "StatelessTypeParameter")]
   // Several differences give one diagnostic.
   [InlineData("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public bool HasValue => true; }", "ConversionFromValue|HasValue")]
   // The attribute in another partial declaration.
   [InlineData("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)] public partial class TestUnion; [System.Runtime.CompilerServices.Union] public partial class TestUnion;", "ConversionFromValue")]
   // A configuration that is error TTRESG085 does not change the list.
   [InlineData("[AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private, ConversionFromValue = ConversionOperatorsGeneration.None)] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", "ConversionFromValue")]
   [InlineData("[AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", "")]
   // A written attribute keeps the type a C# union also with 'SkipCSharpUnion = true', which is error TTRESG085.
   [InlineData("[AdHocUnion<int, string>(SkipCSharpUnion = true, ConversionFromValue = ConversionOperatorsGeneration.None)] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", "ConversionFromValue")]
   // Without a written attribute TTRESG112 is not reported. The generator reports a configuration that does not fit as TTRESG086.
   [InlineData("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)] public partial class TestUnion;", "")]
   [InlineData("[AdHocUnion<string, int>] public partial class TestUnion { public bool HasValue => true; }", "")]
   public void Should_report_differences_only_when_union_attribute_is_written(string declaration, string expectedDifferences)
   {
      var result = Run(declaration);

      AssertDifferences(result, expectedDifferences);
   }

   // The warning does not depend on the language version, because a project that uses the union can compile as C# 15.
   [Theory]
   [InlineData("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", "ConversionFromValue")]
   [InlineData("[AdHocUnion<int, string>] [System.Runtime.CompilerServices.Union] public partial class TestUnion;", "")]
   public void Should_report_differences_when_project_compiles_as_csharp_14(string declaration, string expectedDifferences)
   {
      var result = Run(declaration, LanguageVersion.CSharp14);

      AssertDifferences(result, expectedDifferences);
   }

   // With a union member provider, TTRESG112 lists only the provider and the stateless members.
   // TTRESG086 then omits the rows for ConversionFromValue, the constructor, HasValue and TryGetValue.
   [Fact]
   public void Should_report_only_provider_in_TTRESG086_when_union_without_written_attribute_has_member_provider()
   {
      var result = Run("[AdHocUnion<string, int>(ConversionFromValue = ConversionOperatorsGeneration.None)] public partial class TestUnion : TestUnion.IUnionMembers { public interface IUnionMembers; public TestUnion(Guid id) { } }",
                       diagnosticId: "TTRESG086");

      var message = result.Diagnostics.Should().ContainSingle().Which.GetMessage();
      message.Should().Contain(_DIFFERENCE_TEXTS["UnionMemberProvider"]);
      message.Should().NotContain(_DIFFERENCE_TEXTS["ConversionFromValue"]);
      message.Should().NotContain(_DIFFERENCE_TEXTS["PublicConstructor"]);
   }

   [Fact]
   public void Should_report_message_with_type_name_and_all_differences()
   {
      var result = Run("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)] [System.Runtime.CompilerServices.Union] public partial class TestUnion { public bool HasValue => true; }");

      result.Diagnostics.Should().ContainSingle().Which.GetMessage().Should().Be(
         "The ad hoc union 'TestUnion' has the attribute 'System.Runtime.CompilerServices.UnionAttribute', and the C# compiler treats it differently from its generated members: 'ConversionFromValue' is 'None' (the C# compiler adds an implicit conversion from every member type); the property 'HasValue' of 'TestUnion' is read by the C# compiler for patterns. Change the type, or suppress this warning when the difference is intended.");
   }

   [Fact]
   public void Should_report_configurable_warning_at_type_identifier_and_generate_code()
   {
      var result = Run("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)] public partial class TestUnion; [System.Runtime.CompilerServices.Union] public partial class TestUnion;");

      var diagnostic = result.Diagnostics.Should().ContainSingle().Which;
      diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
      diagnostic.Descriptor.DefaultSeverity.Should().Be(DiagnosticSeverity.Warning);
      diagnostic.Descriptor.IsEnabledByDefault.Should().BeTrue();
      diagnostic.Descriptor.CustomTags.Should().NotContain(WellKnownDiagnosticTags.NotConfigurable);

      // The location is the identifier of the declaration that carries the ad hoc union attribute.
      var location = diagnostic.Location;
      location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(location.SourceSpan).Should().Be("TestUnion");
      location.SourceSpan.Start.Should().Be(result.Source.IndexOf("public partial class TestUnion;", StringComparison.Ordinal) + "public partial class ".Length);

      result.Outputs.Should().ContainSingle().Which.Should().Contain("partial class TestUnion");
   }

   private static void AssertDifferences(RunResult result, string expectedDifferences)
   {
      if (expectedDifferences.Length == 0)
      {
         result.Diagnostics.Should().BeEmpty();
         return;
      }

      var names = expectedDifferences.Split('|');
      var message = result.Diagnostics.Should().ContainSingle().Which.GetMessage();

      foreach (var name in names)
      {
         message.Should().Contain(_DIFFERENCE_TEXTS[name]);
      }

      // The texts of the differences are joined by "; ".
      message.Split("; ").Length.Should().Be(names.Length);
   }

   private sealed record RunResult(string Source, ImmutableArray<Diagnostic> Diagnostics, IReadOnlyList<string> Outputs);

   // The input compilation has errors by definition: the compiler looks for the constructors and the property 'Value' of a union type,
   // and these members are generated. Some declarations of the rows do not compile as a C# union at all.
   // Therefore this runner does not assert the errors of the compiler, and the tests assert only the diagnostics of the generator.
   private static RunResult Run(string declaration, LanguageVersion? languageVersion = null, string diagnosticId = _DIAGNOSTIC_ID)
   {
      var source = $$"""
         #nullable enable
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            {{declaration}}
         }
         """ + _TYPES + CSharp15Polyfills.Source;

      var parseOptions = languageVersion.HasValue ? new CSharpParseOptions(languageVersion.Value) : null;
      var syntaxTree = CSharpSyntaxTree.ParseText(source, parseOptions, "TestUnion.cs");
      var references = TestReferenceAssemblies.With([typeof(AdHocUnionAttribute<,>).Assembly]);
      var compilation = CSharpCompilation.Create("SourceGeneratorTests", [syntaxTree], references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

      var driver = CSharpGeneratorDriver.Create([new AdHocUnionSourceGenerator().AsSourceGenerator()], parseOptions: parseOptions)
                                        .RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);

      var outputs = driver.GetRunResult().Results.SelectMany(r => r.GeneratedSources).Select(s => s.SyntaxTree.ToString()).ToList();

      return new RunResult(source, [.. diagnostics.Where(d => d.Id == diagnosticId)], outputs);
   }
}
