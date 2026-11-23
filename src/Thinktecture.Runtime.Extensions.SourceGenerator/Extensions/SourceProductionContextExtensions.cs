using Thinktecture.CodeAnalysis;

namespace Thinktecture;

public static class SourceProductionContextExtensions
{
   public static void EmitFile(
      this SourceProductionContext context,
      string? typeNamespace,
      ImmutableArray<ContainingTypeState> containingTypes,
      string typeName,
      int numberOfGenerics,
      string? generatedCode,
      string? fileNameSuffix)
   {
      if (String.IsNullOrWhiteSpace(generatedCode))
         return;

      var containingTypeNames = containingTypes.IsDefaultOrEmpty ? null : String.Join(".", containingTypes.Select(t => t.GenericParameters.Length > 0 ? $"{t.Name}`{t.GenericParameters.Length}" : t.Name)) + ".";
      var hintName = $"{(ReferenceEquals(typeNamespace, null) ? null : $"{typeNamespace}.")}{containingTypeNames}{typeName}{(numberOfGenerics > 0 ? $"`{numberOfGenerics}" : null)}{fileNameSuffix}.g.cs";
      context.AddSource(hintName, generatedCode!);
   }

   public static void ReportError(this SourceProductionContext context, Location location, string name, string message)
   {
      context.ReportDiagnostic(Diagnostic.Create(DiagnosticsDescriptors.ErrorDuringGeneration,
                                                 location,
                                                 name, message));
   }
}
