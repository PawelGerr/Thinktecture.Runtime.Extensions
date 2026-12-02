using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Thinktecture.CodeAnalysis.RegularUnions;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

// The unions of this class are not closed (no polyfill of 'IsClosedTypeAttribute'). TTRESG089 applies to them as well.
public class RegularUnionDuplicateParameterNameTests : SourceGeneratorTestsBase
{
   public RegularUnionDuplicateParameterNameTests(ITestOutputHelper output)
      : base(output, 37_000)
   {
   }

   private static string CreateSource(string nestedUnionParameterNames, string furtherArguments = "")
   {
      return $$"""
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.{{nestedUnionParameterNames}}{{furtherArguments}})]
            public partial class Response
            {
               [RegularUnion]
               public abstract partial class Success : Response
               {
                  private Success()
                  {
                  }

                  public sealed class Status : Success;
               }

               [RegularUnion]
               public abstract partial class Failure : Response
               {
                  private Failure()
                  {
                  }

                  public sealed class Status : Failure;
               }
            }
         }
         """;
   }

   [Fact]
   public void Should_report_TTRESG089_when_simple_names_of_nested_cases_collide()
   {
      var result = GetGeneratedOutputsWithDiagnostics<RegularUnionSourceGenerator>(CreateSource("Simple"), typeof(RegularUnionAttribute).Assembly);

      var diagnostic = result.GeneratorDiagnostics.Should().ContainSingle(d => d.Id == "TTRESG089").Subject;
      diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
      diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be("The cases 'Thinktecture.Tests.Response.Success.Status' and 'Thinktecture.Tests.Response.Failure.Status' of the regular union 'Response' get the same parameter name 'status' in 'Switch' and 'Map'. Rename a case or change 'NestedUnionParameterNames'.");
      diagnostic.Location.SourceTree.GetText(TestContext.Current.CancellationToken).ToString(diagnostic.Location.SourceSpan).Should().Be("Response");

      result.Outputs.Keys.Should().NotContain(k => k.EndsWith("Thinktecture.Tests.Response.RegularUnion.g.cs"));
      result.Outputs.Keys.Should().ContainSingle(k => k.EndsWith("Thinktecture.Tests.Response.Success.RegularUnion.g.cs"));
      result.Outputs.Keys.Should().ContainSingle(k => k.EndsWith("Thinktecture.Tests.Response.Failure.RegularUnion.g.cs"));
   }

   [Fact]
   public void Should_not_report_TTRESG089_when_default_names_differ()
   {
      var result = GetGeneratedOutputsWithDiagnostics<RegularUnionSourceGenerator>(CreateSource("Default"), typeof(RegularUnionAttribute).Assembly);

      result.GeneratorDiagnostics.Should().BeEmpty();

      var output = result.Outputs.Single(kvp => kvp.Key.EndsWith("Thinktecture.Tests.Response.RegularUnion.g.cs")).Value;
      output.Should().Contain("successStatus").And.Contain("failureStatus");
   }

   [Fact]
   public void Should_not_report_TTRESG089_when_switch_and_map_are_disabled()
   {
      var result = GetGeneratedOutputsWithDiagnostics<RegularUnionSourceGenerator>(CreateSource("Simple", ", SwitchMethods = SwitchMapMethodsGeneration.None, MapMethods = SwitchMapMethodsGeneration.None"),
                                                                                  typeof(RegularUnionAttribute).Assembly);

      result.GeneratorDiagnostics.Should().BeEmpty();
      result.Outputs.Keys.Should().ContainSingle(k => k.EndsWith("Thinktecture.Tests.Response.RegularUnion.g.cs"));
   }
}
