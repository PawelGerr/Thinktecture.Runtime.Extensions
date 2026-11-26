using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Thinktecture.Extensions;

namespace Thinktecture.Runtime.Tests.Verifiers;

public static class CodeRefactoringVerifier<TRefactoring>
   where TRefactoring : CodeRefactoringProvider, new()
{
   public static async Task VerifyRefactoringAsync(
      string source,
      string fixedSource,
      IEnumerable<Assembly> additionalReferences,
      int? codeActionIndex = null,
      LanguageVersion? languageVersion = null)
   {
      var test = new RefactoringTest(source, fixedSource, additionalReferences, codeActionIndex, languageVersion);
      await test.RunAsync(CancellationToken.None);
   }

   public static async Task VerifyNoRefactoringAsync(
      string source,
      IEnumerable<Assembly> additionalReferences,
      LanguageVersion? languageVersion = null)
   {
      var test = new RefactoringTest(source, source, additionalReferences, null, languageVersion)
                 {
                    CodeActionValidationMode = CodeActionValidationMode.None
                 };

      await test.RunAsync(CancellationToken.None);
   }

   private class RefactoringTest : CSharpCodeRefactoringTest<TRefactoring, DefaultVerifier>
   {
      public RefactoringTest(
         string source,
         string fixedSource,
         IEnumerable<Assembly> additionalReferences,
         int? codeActionIndex,
         LanguageVersion? languageVersion)
      {
         TestCode = source.NormalizeLineEndings();
         FixedCode = fixedSource.NormalizeLineEndings();

         if (codeActionIndex.HasValue)
            CodeActionIndex = codeActionIndex.Value;

         ReferenceAssemblies = TestReferenceAssemblies.Net90;

         TestState.AdditionalReferences.AddRange(TestReferenceAssemblies.WithoutFramework(additionalReferences));

         if (languageVersion.HasValue)
            SolutionTransforms.Add((solution, projectId) => solution.WithProjectParseOptions(projectId, ((CSharpParseOptions)solution.GetProject(projectId)!.ParseOptions!).WithLanguageVersion(languageVersion.Value)));

         this.DisableNullableReferenceWarnings();
      }
   }
}
