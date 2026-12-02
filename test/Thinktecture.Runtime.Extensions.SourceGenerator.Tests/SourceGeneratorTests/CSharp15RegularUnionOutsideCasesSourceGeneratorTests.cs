using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Thinktecture.CodeAnalysis.RegularUnions;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

// Closed regular unions with cases that are not nested in the union type ("outside cases").
public class CSharp15RegularUnionOutsideCasesSourceGeneratorTests : SourceGeneratorTestsBase
{
   public CSharp15RegularUnionOutsideCasesSourceGeneratorTests(ITestOutputHelper output)
      : base(output, 37_000)
   {
   }

   [Fact]
   public async Task Should_generate_positional_record_union_with_outside_cases()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial record Shape(string Name);

                                public sealed record Circle(string Name, double Radius) : Shape(Name);
                                public sealed record Rectangle(string Name, double Width, double Height) : Shape(Name);
                                """);

      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);
      var output = GetOutput(outputs, "Thinktecture.Tests.Shape.RegularUnion.g.cs");

      output.Should().Contain("closed partial record Shape").And.NotContain(" Shape()");
      GetSwitchParameters(output).Should().Equal("circle", "rectangle");

      await VerifyAsync(outputs, "Thinktecture.Tests.Shape.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_union_with_nested_and_outside_cases()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial class Result
                                {
                                   public sealed class Success : Result;

                                   public closed class Failure : Result
                                   {
                                      public sealed class Timeout : Failure;
                                   }
                                }

                                public sealed class NotFound : Result.Failure;

                                public static class Errors
                                {
                                   public sealed class Unauthorized : Result;
                                }
                                """);

      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);
      var output = GetOutput(outputs, "Thinktecture.Tests.Result.RegularUnion.g.cs");

      GetCaseList(output).Should().Equal("global::Thinktecture.Tests.Result.Success",
                                         "global::Thinktecture.Tests.Result.Failure",
                                         "global::Thinktecture.Tests.Result.Failure.Timeout",
                                         "global::Thinktecture.Tests.Errors.Unauthorized",
                                         "global::Thinktecture.Tests.NotFound");
      GetSwitchParameters(output).Should().Equal("notFound", "failureTimeout", "success", "errorsUnauthorized");
      output.Should().Contain("private protected Result()");

      await VerifyAsync(outputs, "Thinktecture.Tests.Result.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_union_with_outside_cases_only()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial class Animal;

                                public sealed class Dog : Animal;
                                public sealed class Cat : Animal;
                                """);

      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);
      var output = GetOutput(outputs, "Thinktecture.Tests.Animal.RegularUnion.g.cs");

      GetCaseList(output).Should().Equal("global::Thinktecture.Tests.Cat", "global::Thinktecture.Tests.Dog");
      GetSwitchParameters(output).Should().Equal("cat", "dog");
      output.Should().Contain("closed partial class Animal").And.Contain("private protected Animal()");

      await VerifyAsync(outputs, "Thinktecture.Tests.Animal.RegularUnion.g.cs");
   }

   [Fact]
   public void Should_order_outside_cases_by_fully_qualified_name_when_file_order_changes()
   {
      var union = ("Union.cs", CreateSource("""
                                            [RegularUnion]
                                            public partial class Result;
                                            """));
      var alpha = ("Alpha.cs", """
                               namespace Thinktecture.Tests.B
                               {
                                  public sealed class Alpha : Result;
                               }
                               """);
      var omega = ("Omega.cs", """
                               namespace Thinktecture.Tests.A
                               {
                                  public sealed class Omega : Result;
                               }
                               """);

      var first = GetUnionOutput(Run(union, alpha, omega), "Thinktecture.Tests.Result.RegularUnion.g.cs");
      var second = GetUnionOutput(Run(union, omega, alpha), "Thinktecture.Tests.Result.RegularUnion.g.cs");

      GetCaseList(first).Should().Equal("global::Thinktecture.Tests.A.Omega", "global::Thinktecture.Tests.B.Alpha");
      second.Should().Be(first);
   }

   [Theory]
   [InlineData("Result")]
   [InlineData("Thinktecture.Tests.Result")]
   [InlineData("global::Thinktecture.Tests.Result")]
   public void Should_find_outside_case_when_base_name_is_qualified(string baseText)
   {
      var source = CreateSource($$"""
                                  [RegularUnion]
                                  public partial class Result;

                                  public sealed class NotFound : {{baseText}};
                                  """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.Result.RegularUnion.g.cs");

      GetCaseList(output).Should().Equal("global::Thinktecture.Tests.NotFound");
   }

   [Fact]
   public void Should_find_outside_case_when_base_is_using_alias()
   {
      var result = Run(("Union.cs", CreateSource("""
                                                 [RegularUnion]
                                                 public partial class Result;
                                                 """)),
                       ("Case.cs", """
                                   using R = Thinktecture.Tests.Result;

                                   namespace Thinktecture.Tests.Cases
                                   {
                                      public sealed class NotFound : R;
                                   }
                                   """));

      GetCaseList(GetUnionOutput(result, "Thinktecture.Tests.Result.RegularUnion.g.cs")).Should().Equal("global::Thinktecture.Tests.Cases.NotFound");
   }

   [Fact]
   public void Should_find_outside_case_when_base_is_global_using_alias()
   {
      var result = Run(("Union.cs", CreateSource("""
                                                 [RegularUnion]
                                                 public partial class Result;
                                                 """)),
                       ("Usings.cs", """
                                     global using R = Thinktecture.Tests.Result;
                                     """),
                       ("Case.cs", """
                                   namespace Thinktecture.Tests.Cases
                                   {
                                      public sealed class NotFound : R;
                                   }
                                   """));

      GetCaseList(GetUnionOutput(result, "Thinktecture.Tests.Result.RegularUnion.g.cs")).Should().Equal("global::Thinktecture.Tests.Cases.NotFound");
   }

   [Fact]
   public void Should_find_outside_case_when_base_is_alias_of_alias()
   {
      var result = Run(("Union.cs", CreateSource("""
                                                 [RegularUnion]
                                                 public partial class Result;
                                                 """)),
                       ("Case.cs", """
                                   using A = Thinktecture.Tests.Result;

                                   namespace Thinktecture.Tests.Cases
                                   {
                                      using B = A;

                                      public sealed class X : B;
                                   }
                                   """));

      GetCaseList(GetUnionOutput(result, "Thinktecture.Tests.Result.RegularUnion.g.cs")).Should().Equal("global::Thinktecture.Tests.Cases.X");
   }

   [Fact]
   public void Should_find_outside_case_when_referenced_assembly_has_type_with_same_name()
   {
      var otherCompilation = CSharpCompilation.Create("OtherAssembly",
                                                      [CSharpSyntaxTree.ParseText("namespace Thinktecture.Tests { public class NotFound { } }", cancellationToken: TestContext.Current.CancellationToken)],
                                                      TestReferenceAssemblies.Framework,
                                                      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

      var result = GetGeneratedOutputsWithDiagnostics<RegularUnionSourceGenerator>([("Union.cs", CreateSource("""
                                                                                                              [RegularUnion]
                                                                                                              public partial class Result;

                                                                                                              public sealed class NotFound : Result;
                                                                                                              """))],
                                                                                   [otherCompilation.ToMetadataReference()]);

      GetCaseList(GetUnionOutput(result, "Thinktecture.Tests.Result.RegularUnion.g.cs")).Should().Equal("global::Thinktecture.Tests.NotFound");
   }

   [Fact]
   public void Should_find_subtypes_of_outside_intermediate_when_it_is_not_closed()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial class Result;

                                public abstract class Failure : Result
                                {
                                   private Failure()
                                   {
                                   }

                                   public sealed class Timeout : Failure;
                                }
                                """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.Result.RegularUnion.g.cs");

      GetCaseList(output).Should().Equal("global::Thinktecture.Tests.Failure", "global::Thinktecture.Tests.Failure.Timeout");
      GetSwitchParameters(output).Should().Equal("failureTimeout");
   }

   [Theory]
   [InlineData(false)]
   [InlineData(true)]
   public void Should_find_partial_outside_case_across_files(bool baseListInBothFiles)
   {
      var result = Run(("Union.cs", CreateSource("""
                                                 [RegularUnion]
                                                 public partial class Result;
                                                 """)),
                       ("Case1.cs", """
                                    namespace Thinktecture.Tests
                                    {
                                       public sealed partial class NotFound : Result;
                                    }
                                    """),
                       ("Case2.cs", $$"""
                                      namespace Thinktecture.Tests
                                      {
                                         public sealed partial class NotFound{{(baseListInBothFiles ? " : Result" : "")}};
                                      }
                                      """));

      GetCaseList(GetUnionOutput(result, "Thinktecture.Tests.Result.RegularUnion.g.cs")).Should().Equal("global::Thinktecture.Tests.NotFound");
   }

   [Fact]
   public void Should_find_subtypes_of_outside_intermediate()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial class Result;

                                public closed class Failure : Result
                                {
                                   public sealed class Timeout : Failure;
                                }

                                public sealed class NotFound : Failure;
                                """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.Result.RegularUnion.g.cs");

      GetCaseList(output).Should().BeEquivalentTo("global::Thinktecture.Tests.Failure",
                                                  "global::Thinktecture.Tests.Failure.Timeout",
                                                  "global::Thinktecture.Tests.NotFound");

      var parameters = GetSwitchParameters(output);
      parameters.Should().BeEquivalentTo("failureTimeout", "notFound");
      parameters.Should().NotContain("failure");
   }

   // The nested cases alone cannot be ordered, because the base type of 'NotFound' is an outside case.
   // The attribute pipeline fails for them, and the discovery must replace that result with the state of all cases.
   [Fact]
   public void Should_generate_union_when_nested_case_derives_from_outside_intermediate()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial class Result
                                {
                                   public sealed class NotFound : Failure;
                                }

                                public closed class Failure : Result;
                                """);

      var result = GetGeneratedOutputsWithDiagnostics<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      result.GeneratorDiagnostics.Should().BeEmpty();

      var output = GetOutput(result.Outputs, "Thinktecture.Tests.Result.RegularUnion.g.cs");
      GetCaseList(output).Should().Equal("global::Thinktecture.Tests.Result.NotFound", "global::Thinktecture.Tests.Failure");
      GetSwitchParameters(output).Should().Equal("notFound");
   }

   [Fact]
   public void Should_not_emit_parameter_of_nested_union_when_it_has_only_outside_subtypes()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial class Result
                                {
                                   [RegularUnion]
                                   public partial class Failure : Result;
                                }

                                public sealed class NotFound : Result.Failure;
                                """);

      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      GetSwitchParameters(GetOutput(outputs, "Thinktecture.Tests.Result.RegularUnion.g.cs")).Should().Equal("notFound");
      GetOutput(outputs, "Thinktecture.Tests.Result.Failure.RegularUnion.g.cs").Should().Contain("closed partial class Failure").And.Contain("private protected Failure()");
   }

   [Fact]
   public void Should_generate_conversion_only_for_unique_single_argument_constructors_when_nested_and_outside_cases_share_a_type()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial class Result
                                {
                                   public sealed class A : Result
                                   {
                                      public A(string value)
                                      {
                                      }
                                   }
                                }

                                public sealed class B : Result
                                {
                                   public B(string value)
                                   {
                                   }
                                }

                                public sealed class C : Result
                                {
                                   public C(int value)
                                   {
                                   }
                                }
                                """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.Result.RegularUnion.g.cs");

      output.Should().NotContain("operator global::Thinktecture.Tests.Result(string");
      CountOccurrences(output, "operator global::Thinktecture.Tests.Result(int").Should().Be(1);
   }

   [Theory]
   [InlineData("Default", "failureNotFound", "errorsGone", "missing")]
   [InlineData("Simple", "notFound", "gone", "missing")]
   public void Should_name_parameters_of_outside_cases(string nestedUnionParameterNames, string failureNotFound, string errorsGone, string missing)
   {
      var source = CreateSource($$"""
                                  [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.{{nestedUnionParameterNames}})]
                                  public partial class Result
                                  {
                                     public closed class Failure : Result
                                     {
                                        public sealed class NotFound : Failure;
                                     }
                                  }

                                  public static class Errors
                                  {
                                     public sealed class Gone : Result;
                                  }

                                  public sealed class Missing : Result;
                                  """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.Result.RegularUnion.g.cs");

      GetSwitchParameters(output).Should().BeEquivalentTo(failureNotFound, errorsGone, missing);
   }

   [Theory]
   [InlineData("Default", "ok", "bLost")]
   [InlineData("Simple", "ok", "lost")]
   public void Should_name_parameters_of_outside_cases_when_union_is_nested(string nestedUnionParameterNames, string ok, string lost)
   {
      var source = CreateSource($$"""
                                  public partial class A
                                  {
                                     [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.{{nestedUnionParameterNames}})]
                                     public partial class Result
                                     {
                                        public sealed class Ok : Result;
                                     }
                                  }

                                  public static class B
                                  {
                                     public sealed class Lost : A.Result;
                                  }
                                  """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.A.Result.RegularUnion.g.cs");

      GetSwitchParameters(output).Should().BeEquivalentTo(ok, lost);
   }

   [Fact]
   public void Should_keep_private_constructor_when_all_cases_are_nested()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial class TestUnion
                                {
                                   public sealed class A : TestUnion;
                                   public sealed class B : TestUnion;
                                }
                                """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");

      output.Should().Contain("private TestUnion()").And.NotContain("private protected");
   }

   [Fact]
   public void Should_not_emit_constructor_when_union_with_outside_cases_declares_one()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial class Result
                                {
                                   protected Result()
                                   {
                                   }
                                }

                                public sealed class NotFound : Result;
                                """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.Result.RegularUnion.g.cs");

      GetCaseList(output).Should().Equal("global::Thinktecture.Tests.NotFound");
      output.Should().NotContain(" Result()").And.NotContain("private protected");
   }

   [Theory]
   [InlineData("public sealed class X<T> : Result;")]
   [InlineData("public static class Holder<T> { public sealed class X : Result; }")]
   public void Should_not_generate_part_when_outside_case_is_generic(string outsideCase)
   {
      var source = CreateSource($$"""
                                  [RegularUnion]
                                  public partial class Result
                                  {
                                     public sealed class Ok : Result;
                                  }

                                  {{outsideCase}}
                                  """);

      var result = GetGeneratedOutputsWithDiagnostics<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      result.Outputs.Keys.Should().NotContain(k => k.EndsWith("Thinktecture.Tests.Result.RegularUnion.g.cs", StringComparison.Ordinal));
      result.GeneratorDiagnostics.Should().BeEmpty();
   }

   [Fact]
   public void Should_not_generate_part_when_outside_case_is_file_local()
   {
      var result = Run(("Union.cs", CreateSource("""
                                                 [RegularUnion]
                                                 public partial class Result
                                                 {
                                                    public sealed class Ok : Result;
                                                 }

                                                 file sealed class X : Result;
                                                 """)));

      result.Outputs.Keys.Should().NotContain(k => k.EndsWith("Thinktecture.Tests.Result.RegularUnion.g.cs", StringComparison.Ordinal));
      result.GeneratorDiagnostics.Should().BeEmpty();
   }

   [Fact]
   public void Should_generate_part_when_file_local_class_derives_from_other_type_with_same_name()
   {
      var result = Run(("Union.cs", CreateSource("""
                                                 [RegularUnion]
                                                 public partial class Result
                                                 {
                                                    public sealed class Ok : Result;
                                                 }

                                                 namespace Other
                                                 {
                                                    public class Result
                                                    {
                                                    }

                                                    file sealed class X : Result;
                                                 }
                                                 """)));

      GetCaseList(GetUnionOutput(result, "Thinktecture.Tests.Result.RegularUnion.g.cs")).Should().Equal("global::Thinktecture.Tests.Result.Ok");
   }

   [Fact]
   public void Should_ignore_outside_class_when_union_is_generic()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial class Result<T>
                                {
                                   protected Result()
                                   {
                                   }

                                   public sealed class Ok : Result<T>;
                                }

                                public sealed class X : Result<int>;
                                """);

      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      GetCaseList(outputs.Values.Should().ContainSingle().Subject).Should().NotContain(t => t.Contains(".X", StringComparison.Ordinal));
   }

   [Fact]
   public void Should_ignore_outside_class_when_union_is_declared_abstract()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public abstract partial class Result
                                {
                                   protected Result()
                                   {
                                   }

                                   public sealed class Ok : Result;
                                }

                                public sealed class X : Result;
                                """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.Result.RegularUnion.g.cs");

      GetCaseList(output).Should().Equal("global::Thinktecture.Tests.Result.Ok");
   }

   [Fact]
   public void Should_ignore_outside_class_when_language_version_is_csharp_14()
   {
      var source = CreateSource("""
                                [RegularUnion]
                                public partial class Result
                                {
                                   protected Result()
                                   {
                                   }

                                   public sealed class Ok : Result;
                                }

                                public sealed class X : Result;
                                """);

      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, LanguageVersion.CSharp14, typeof(RegularUnionAttribute).Assembly);

      GetCaseList(GetOutput(outputs, "Thinktecture.Tests.Result.RegularUnion.g.cs")).Should().Equal("global::Thinktecture.Tests.Result.Ok");
   }

   [Fact]
   public void Should_assign_outside_cases_to_the_right_union_when_two_unions_have_the_same_name()
   {
      var source = CreateSource("""
                                namespace N1
                                {
                                   [RegularUnion]
                                   public partial class Result;

                                   public sealed class X : Result;
                                }

                                namespace N2
                                {
                                   [RegularUnion]
                                   public partial class Result;

                                   public sealed class Y : Result;
                                }
                                """);

      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      GetCaseList(GetOutput(outputs, "Thinktecture.Tests.N1.Result.RegularUnion.g.cs")).Should().Equal("global::Thinktecture.Tests.N1.X");
      GetCaseList(GetOutput(outputs, "Thinktecture.Tests.N2.Result.RegularUnion.g.cs")).Should().Equal("global::Thinktecture.Tests.N2.Y");
   }

   [Fact]
   public void Should_generate_union_with_outside_cases_when_attribute_is_Union()
   {
      var source = CreateSource("""
                                [Union]
                                public partial class Animal;

                                public sealed class Dog : Animal;
                                """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.Animal.RegularUnion.g.cs");

      GetCaseList(output).Should().Equal("global::Thinktecture.Tests.Dog");
      output.Should().Contain("private protected Animal()");
   }

   [Fact]
   public void Should_list_outside_cases_when_switch_and_map_are_disabled()
   {
      var source = CreateSource("""
                                [RegularUnion(SwitchMethods = SwitchMapMethodsGeneration.None, MapMethods = SwitchMapMethodsGeneration.None)]
                                public partial class Animal;

                                public sealed class Dog : Animal;
                                """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.Animal.RegularUnion.g.cs");

      GetCaseList(output).Should().Equal("global::Thinktecture.Tests.Dog");
      output.Should().NotContain(" Switch").And.NotContain(" Map");
   }

   [Theory]
   [InlineData("Simple", "NotFound", "notFound")]
   [InlineData("Default", "FailureNotFound", "failureNotFound")]
   public void Should_report_TTRESG089_when_nested_and_outside_case_get_the_same_parameter_name(string nestedUnionParameterNames, string outsideCase, string parameterName)
   {
      var source = CreateSource($$"""
                                  [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.{{nestedUnionParameterNames}})]
                                  public partial class Result
                                  {
                                     public abstract class Failure : Result
                                     {
                                        private Failure()
                                        {
                                        }

                                        public sealed class NotFound : Failure;
                                     }
                                  }

                                  public sealed class {{outsideCase}} : Result;
                                  """);

      var result = GetGeneratedOutputsWithDiagnostics<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      result.GeneratorDiagnostics.Should().ContainSingle(d => d.Id == "TTRESG089")
            .Which.GetMessage(CultureInfo.InvariantCulture).Should().Be($"The cases 'Thinktecture.Tests.Result.Failure.NotFound' and 'Thinktecture.Tests.{outsideCase}' of the regular union 'Result' get the same parameter name '{parameterName}' in 'Switch' and 'Map'. Rename a case or change 'NestedUnionParameterNames'.");
      result.Outputs.Keys.Should().NotContain(k => k.EndsWith("Thinktecture.Tests.Result.RegularUnion.g.cs", StringComparison.Ordinal));
   }

   [Fact]
   public void Should_not_report_TTRESG089_when_colliding_list_is_not_emitted()
   {
      var source = CreateSource("""
                                [RegularUnion(SwitchMethods = SwitchMapMethodsGeneration.None,
                                              MapMethods = SwitchMapMethodsGeneration.Default,
                                              NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
                                [UnionSwitchMapOverload(StopAt = [typeof(Failure)])]
                                public partial class Result
                                {
                                   public sealed class A : Result;

                                   public abstract class Failure : Result
                                   {
                                      private Failure()
                                      {
                                      }

                                      public sealed class X : Failure;
                                   }

                                   public abstract class Other : Result
                                   {
                                      private Other()
                                      {
                                      }

                                      public sealed class Failure : Other;
                                   }
                                }
                                """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.Result.RegularUnion.g.cs");

      output.Should().Contain(" Map<");
   }

   [Fact]
   public void Should_not_report_TTRESG089_when_names_never_meet_in_one_signature()
   {
      var source = CreateSource("""
                                [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
                                public partial class Result
                                {
                                   public abstract class NotFound : Result
                                   {
                                      private NotFound()
                                      {
                                      }

                                      public sealed class Leaf : NotFound;
                                   }

                                   public abstract class Other : Result
                                   {
                                      private Other()
                                      {
                                      }

                                      public sealed class NotFound : Other;
                                   }
                                }
                                """);

      var output = GetSingleUnionOutput(source, "Thinktecture.Tests.Result.RegularUnion.g.cs");

      GetSwitchParameters(output).Should().BeEquivalentTo("leaf", "notFound");
   }

   private static string CreateSource(string declarations)
   {
      return $$"""
               using System;
               using Thinktecture;

               namespace Thinktecture.Tests
               {
               {{declarations}}
               }
               """ + CSharp15Polyfills.Source;
   }

   // A single file. 'GetGeneratedOutputs' asserts that the generator reports no error.
   private static string GetSingleUnionOutput(string source, string fileName)
   {
      return GetOutput(GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly), fileName);
   }

   private static GeneratorResult Run(params (string Path, string Source)[] sources)
   {
      return GetGeneratedOutputsWithDiagnostics<RegularUnionSourceGenerator>(sources, []);
   }

   private static string GetUnionOutput(GeneratorResult result, string fileName)
   {
      result.GeneratorDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

      return GetOutput(result.Outputs, fileName);
   }

   private static string GetOutput(Dictionary<string, string> outputs, string fileName)
   {
      var matchingOutputs = outputs.Where(kvp => kvp.Key.EndsWith(fileName, StringComparison.Ordinal)).ToList();
      matchingOutputs.Should().HaveCount(1, $"the output '{fileName}' must exist once. Available outputs: {String.Join(", ", outputs.Keys)}");

      return matchingOutputs[0].Value;
   }

   // The 'typeof' entries of the 'TypeMembers' list of the generated metadata, in their order.
   private static List<string> GetCaseList(string output)
   {
      var start = output.IndexOf("TypeMembers = new", StringComparison.Ordinal);
      var end = output.IndexOf(".AsReadOnly()", start, StringComparison.Ordinal);

      return Regex.Matches(output.Substring(start, end - start), @"typeof\(([^)]+)\)")
                  .Select(m => m.Groups[1].Value)
                  .ToList();
   }

   // The parameter names of the first 'Switch' overload, in their order.
   private static List<string> GetSwitchParameters(string output)
   {
      var start = output.IndexOf(" void Switch(", StringComparison.Ordinal);

      if (start < 0)
         return [];

      var end = output.IndexOf("\n   {", start, StringComparison.Ordinal);

      return Regex.Matches(output.Substring(start, end - start), @"global::System\.Action<[^>]+> @?(\w+)")
                  .Select(m => m.Groups[1].Value)
                  .ToList();
   }

   private static int CountOccurrences(string text, string value)
   {
      return Regex.Matches(text, Regex.Escape(value)).Count;
   }
}
