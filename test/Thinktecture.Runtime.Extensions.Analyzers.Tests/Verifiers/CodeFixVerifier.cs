using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Thinktecture.Extensions;

namespace Thinktecture.Runtime.Tests.Verifiers;

public static class CodeFixVerifier<TAnalyzer, TCodeFix>
   where TAnalyzer : DiagnosticAnalyzer, new()
   where TCodeFix : CodeFixProvider, new()
{
   public static DiagnosticResult Diagnostic(string diagnosticId)
   {
      return CSharpCodeFixVerifier<TAnalyzer, TCodeFix, DefaultVerifier>.Diagnostic(diagnosticId);
   }

   public static DiagnosticResult Diagnostic(string diagnosticId, string message)
   {
      return CSharpCodeFixVerifier<TAnalyzer, TCodeFix, DefaultVerifier>.Diagnostic(new DiagnosticDescriptor(diagnosticId, "", message, "", DiagnosticSeverity.Error, true));
   }

   public static DiagnosticResult Diagnostic(DiagnosticDescriptor diagnosticDescriptor)
   {
      return CSharpCodeFixVerifier<TAnalyzer, TCodeFix, DefaultVerifier>.Diagnostic(diagnosticDescriptor);
   }

   public static Task VerifyAnalyzerAsync(
      string source,
      IEnumerable<Assembly> additionalReferences,
      params DiagnosticResult[] expected)
   {
      return VerifyAnalyzerAsync(source, additionalReferences, null, expected);
   }

   public static async Task VerifyAnalyzerAsync(
      string source,
      IEnumerable<Assembly> additionalReferences,
      int? numberOfFixes,
      params DiagnosticResult[] expected)
   {
      var test = new CodeFixTest(source, null, additionalReferences, numberOfFixes, expected: expected);
      await test.RunAsync(CancellationToken.None);
   }

   public static Task VerifyCodeFixAsync(
      string source,
      string fixedSource,
      IEnumerable<Assembly> additionalReferences,
      params DiagnosticResult[] expected)
   {
      return VerifyCodeFixAsync(source, fixedSource, additionalReferences, null, expected);
   }

   public static async Task VerifyCodeFixAsync(
      string source,
      string fixedSource,
      IEnumerable<Assembly> additionalReferences,
      int? numberOfFixes,
      params DiagnosticResult[] expected)
   {
      var test = new CodeFixTest(source, fixedSource, additionalReferences, numberOfFixes, expected: expected);
      await test.RunAsync(CancellationToken.None);
   }

   public static async Task VerifyCodeFixAsync(
      string source,
      string fixedSource,
      IEnumerable<Assembly> additionalReferences,
      CompilerDiagnostics? compilerDiagnostics = null,
      int? codeActionIndex = null,
      params DiagnosticResult[] expected)
   {
      var test = new CodeFixTest(source, fixedSource, additionalReferences, null, compilerDiagnostics, codeActionIndex, expected);
      await test.RunAsync(CancellationToken.None);
   }

   /// <summary>
   /// Verifies a code fix over several documents with the given source generators. A diagnostic that a generator reports is expected like a compiler diagnostic.
   /// The generated sources are not compared, and an iteration count is set only when the argument has a value.
   /// </summary>
   public static async Task VerifyCodeFixAsync(
      (string FileName, string Source)[] sources,
      (string FileName, string Source)[] fixedSources,
      IEnumerable<Assembly> additionalReferences,
      Type[] generators,
      int? numberOfIncrementalIterations,
      int? numberOfFixAllIterations,
      params DiagnosticResult[] expected)
   {
      var test = new GeneratorCodeFixTest(generators);

      foreach (var (fileName, source) in sources)
      {
         test.TestState.Sources.Add((fileName, source.NormalizeLineEndings()!));
      }

      foreach (var (fileName, source) in fixedSources)
      {
         test.FixedState.Sources.Add((fileName, source.NormalizeLineEndings()!));
      }

      test.ExpectedDiagnostics.AddRange(expected);

      if (numberOfIncrementalIterations.HasValue)
         test.NumberOfIncrementalIterations = numberOfIncrementalIterations.Value;

      if (numberOfFixAllIterations.HasValue)
         test.NumberOfFixAllIterations = numberOfFixAllIterations.Value;

      test.ReferenceAssemblies = TestReferenceAssemblies.Net90;
      test.TestState.AdditionalReferences.AddRange(TestReferenceAssemblies.WithoutFramework(additionalReferences));
      test.CodeFixTestBehaviors = CodeFixTestBehaviors.SkipLocalDiagnosticCheck;
      test.TestBehaviors |= TestBehaviors.SkipGeneratedSourcesCheck;
      test.DisableNullableReferenceWarnings();

      await test.RunAsync(CancellationToken.None);
   }

   private sealed class GeneratorCodeFixTest(Type[] generators) : CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier>
   {
      protected override IEnumerable<Type> GetSourceGenerators()
      {
         return generators;
      }
   }

   private class CodeFixTest : CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier>
   {
      public CodeFixTest(
         string source,
         string fixedSource,
         IEnumerable<Assembly> additionalReferences,
         int? numberOfFixes,
         CompilerDiagnostics? compilerDiagnostics = null,
         int? codeActionIndex = null,
         params DiagnosticResult[] expected)
      {
         TestCode = source.NormalizeLineEndings();
         FixedCode = fixedSource.NormalizeLineEndings();
         ExpectedDiagnostics.AddRange(expected);
         NumberOfIncrementalIterations = numberOfFixes;
         NumberOfFixAllIterations = numberOfFixes;

         if (compilerDiagnostics is not null)
            CompilerDiagnostics = compilerDiagnostics.Value;

         if (codeActionIndex is not null)
            CodeActionIndex = codeActionIndex.Value;

         ReferenceAssemblies = TestReferenceAssemblies.Net90;

         TestState.AdditionalReferences.AddRange(TestReferenceAssemblies.WithoutFramework(additionalReferences));

         CodeFixTestBehaviors = CodeFixTestBehaviors.SkipLocalDiagnosticCheck;
         this.DisableNullableReferenceWarnings();
      }
   }
}
