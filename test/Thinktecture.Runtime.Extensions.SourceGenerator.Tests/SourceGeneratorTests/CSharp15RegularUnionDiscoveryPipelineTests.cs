using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Thinktecture.CodeAnalysis.RegularUnions;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

// The discovery of outside cases runs on every edit, because its input contains the compilation.
// These tests reuse one driver for two runs and check that an edit scans only the edited tree and keeps the outputs cached.
public class CSharp15RegularUnionDiscoveryPipelineTests
{
   private const string _UNION_SOURCE = """
                                        using Thinktecture;

                                        namespace Thinktecture.Tests
                                        {
                                           [RegularUnion]
                                           public partial class TestUnion
                                           {
                                              public sealed class Nested : TestUnion;
                                           }
                                        }
                                        """ + CSharp15Polyfills.Source;

   private const string _CASE_SOURCE = """
                                       namespace Thinktecture.Tests
                                       {
                                          public sealed class Outside : TestUnion;
                                       }
                                       """;

   private const string _NO_CASE_SOURCE = """
                                          namespace Thinktecture.Tests
                                          {
                                             public sealed class Unrelated;
                                          }
                                          """;

   private const string _UNRELATED_SOURCE = """
                                            namespace Thinktecture.Tests
                                            {
                                               public class Other
                                               {
                                                  public int Calculate() { return 1; }
                                               }
                                            }
                                            """;

   private const string _UNRELATED_SOURCE_EDITED = """
                                                   namespace Thinktecture.Tests
                                                   {
                                                      public class Other
                                                      {
                                                         public int Calculate() { return 1 + 41; }
                                                      }
                                                   }
                                                   """;

   [Fact]
   public void Should_scan_only_the_edited_tree_when_an_existing_file_changes()
   {
      var (_, result) = RunTwice(_CASE_SOURCE, _UNRELATED_SOURCE, unrelatedSourceAfterEdit: _UNRELATED_SOURCE_EDITED);

      var reasons = result.TrackedSteps[RegularUnionSourceGenerator.TREE_SUMMARY_TRACKING_NAME]
                          .SelectMany(s => s.Outputs)
                          .Select(o => o.Reason)
                          .ToList();

      reasons.Should().HaveCount(3);
      reasons.Count(r => r == IncrementalStepRunReason.Cached).Should().Be(2);
      reasons.Single(r => r != IncrementalStepRunReason.Cached).Should().BeOneOf(IncrementalStepRunReason.Unchanged, IncrementalStepRunReason.Modified);
   }

   [Fact]
   public void Should_not_regenerate_union_when_unrelated_file_changes()
   {
      var (_, result) = RunTwice(_CASE_SOURCE, _UNRELATED_SOURCE, unrelatedSourceAfterEdit: _UNRELATED_SOURCE_EDITED);

      var outputSteps = result.TrackedOutputSteps.SelectMany(kvp => kvp.Value).ToList();
      outputSteps.Should().NotBeEmpty();
      outputSteps.SelectMany(s => s.Outputs).Should().OnlyContain(o => o.Reason == IncrementalStepRunReason.Cached);
   }

   [Fact]
   public void Should_regenerate_union_when_outside_case_is_added_in_another_file()
   {
      var (_, result) = RunTwice(_NO_CASE_SOURCE, _UNRELATED_SOURCE, caseSourceAfterEdit: _CASE_SOURCE);

      var output = GetUnionOutput(result);
      output.Should().Contain("typeof(global::Thinktecture.Tests.Outside)").And.Contain("private protected TestUnion()");
   }

   [Fact]
   public void Should_regenerate_union_when_outside_case_is_removed()
   {
      var (firstResult, result) = RunTwice(_CASE_SOURCE, _UNRELATED_SOURCE, caseSourceAfterEdit: _NO_CASE_SOURCE);

      GetUnionOutput(firstResult).Should().Contain("typeof(global::Thinktecture.Tests.Outside)").And.Contain("private protected TestUnion()");

      var output = GetUnionOutput(result);
      output.Should().Contain("private TestUnion()").And.NotContain("typeof(global::Thinktecture.Tests.Outside)");
   }

   private static (GeneratorRunResult First, GeneratorRunResult Second) RunTwice(
      string caseSource,
      string unrelatedSource,
      string caseSourceAfterEdit = null,
      string unrelatedSourceAfterEdit = null)
   {
      var cancellationToken = TestContext.Current.CancellationToken;
      var unionTree = CSharpSyntaxTree.ParseText(_UNION_SOURCE, path: "Union.cs", cancellationToken: cancellationToken);
      var caseTree = CSharpSyntaxTree.ParseText(caseSource, path: "Case.cs", cancellationToken: cancellationToken);
      var unrelatedTree = CSharpSyntaxTree.ParseText(unrelatedSource, path: "Unrelated.cs", cancellationToken: cancellationToken);

      var compilation = CSharpCompilation.Create("DiscoveryPipelineTests",
                                                 [unionTree, caseTree, unrelatedTree],
                                                 TestReferenceAssemblies.With([typeof(RegularUnionAttribute).Assembly]),
                                                 new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

      GeneratorDriver driver = CSharpGeneratorDriver.Create([new RegularUnionSourceGenerator().AsSourceGenerator()],
                                                            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

      driver = driver.RunGenerators(compilation, cancellationToken);
      var firstResult = driver.GetRunResult().Results.Single();

      var editedCompilation = compilation;

      if (!ReferenceEquals(caseSourceAfterEdit, null))
         editedCompilation = editedCompilation.ReplaceSyntaxTree(caseTree, CSharpSyntaxTree.ParseText(caseSourceAfterEdit, path: "Case.cs", cancellationToken: cancellationToken));

      if (!ReferenceEquals(unrelatedSourceAfterEdit, null))
         editedCompilation = editedCompilation.ReplaceSyntaxTree(unrelatedTree, CSharpSyntaxTree.ParseText(unrelatedSourceAfterEdit, path: "Unrelated.cs", cancellationToken: cancellationToken));

      driver = driver.RunGenerators(editedCompilation, cancellationToken);

      return (firstResult, driver.GetRunResult().Results.Single());
   }

   private static string GetUnionOutput(GeneratorRunResult result)
   {
      result.Diagnostics.Should().BeEmpty();

      return result.GeneratedSources
                   .Should().ContainSingle(s => s.HintName.EndsWith("Thinktecture.Tests.TestUnion.RegularUnion.g.cs"))
                   .Subject.SourceText.ToString();
   }
}
