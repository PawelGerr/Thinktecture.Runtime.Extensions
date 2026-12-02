using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Thinktecture.Extensions;

namespace Thinktecture.Runtime.Tests.Verifiers;

public static class AnalyzerVerifier<TAnalyzer>
   where TAnalyzer : DiagnosticAnalyzer, new()
{
   public static DiagnosticResult Diagnostic(string diagnosticId)
   {
      return CSharpAnalyzerVerifier<TAnalyzer, DefaultVerifier>.Diagnostic(diagnosticId);
   }

   public static Task VerifyAnalyzerAsync(
      string source,
      params DiagnosticResult[] expected)
   {
      return VerifyAnalyzerAsync(source, [], expected);
   }

   public static async Task VerifyAnalyzerAsync(
      string source,
      IEnumerable<Assembly> additionalReferences,
      params DiagnosticResult[] expected)
   {
      var test = new AnalyzerTest(source, additionalReferences, expected);
      await test.RunAsync(CancellationToken.None);
   }

   public static async Task VerifyAnalyzerAsync(
      string source,
      (string FileName, string Source)[] additionalSources,
      IEnumerable<Assembly> additionalReferences,
      params DiagnosticResult[] expected)
   {
      var test = new AnalyzerTest(source, additionalReferences, expected);

      foreach (var additionalSource in additionalSources)
      {
         test.TestState.Sources.Add((additionalSource.FileName, additionalSource.Source));
      }

      await test.RunAsync(CancellationToken.None);
   }

   public static async Task VerifyAnalyzerAsync(
      string source,
      IEnumerable<Assembly> additionalReferences,
      LanguageVersion languageVersion,
      params DiagnosticResult[] expected)
   {
      var test = new AnalyzerTest(source, additionalReferences, expected);
      test.SolutionTransforms.Add((solution, projectId) => solution.WithProjectParseOptions(projectId, ((CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!).WithLanguageVersion(languageVersion)));
      await test.RunAsync(CancellationToken.None);
   }

   /// <summary>
   /// Verifies the analyzer on the compilation that the given source generators produce. A diagnostic that a generator reports is expected like a compiler diagnostic.
   /// The generated sources are not compared.
   /// </summary>
   public static async Task VerifyAnalyzerAsync(
      string source,
      IEnumerable<Assembly> additionalReferences,
      Type[] generators,
      params DiagnosticResult[] expected)
   {
      var test = new AnalyzerTest(source, additionalReferences, expected) { Generators = generators };
      test.TestBehaviors |= TestBehaviors.SkipGeneratedSourcesCheck;
      await test.RunAsync(CancellationToken.None);
   }

   private class AnalyzerTest : CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
   {
      public Type[] Generators { get; init; } = [];

      public AnalyzerTest(
         string source,
         IEnumerable<Assembly> additionalReferences,
         params DiagnosticResult[] expected)
      {
         TestCode = source;
         ExpectedDiagnostics.AddRange(expected);
         ReferenceAssemblies = TestReferenceAssemblies.Net90;

         TestState.AdditionalReferences.AddRange(TestReferenceAssemblies.WithoutFramework(additionalReferences));

         this.DisableNullableReferenceWarnings();
      }

      protected override IEnumerable<Type> GetSourceGenerators()
      {
         return Generators;
      }
   }
}
