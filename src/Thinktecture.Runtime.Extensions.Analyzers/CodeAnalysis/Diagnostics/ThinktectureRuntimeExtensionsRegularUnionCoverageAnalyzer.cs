using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Thinktecture.CodeAnalysis.Diagnostics;

/// <summary>
/// TTRESG090: a class that derives from a regular union of the current compilation, but that the generated code of the union does not cover.
/// This is the safety net for every gap of the discovery of cases, for example a case that another source generator emits.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ThinktectureRuntimeExtensionsRegularUnionCoverageAnalyzer : DiagnosticAnalyzer
{
   private const string _METADATA_OWNER_TYPE_NAME = "Thinktecture.Internal.IMetadataOwner";
   private const string _METADATA_PROPERTY_NAME = "Metadata";

   /// <inheritdoc />
   public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [DiagnosticsDescriptors.RegularUnionCaseNotCoveredByGeneratedCode];

   /// <inheritdoc />
   public override void Initialize(AnalysisContext context)
   {
      // With 'None' a class that only another source generator declares is never analyzed.
      // 'ReportDiagnostics' is not set, because the compiler drops an analyzer diagnostic at a location in generated code; such a class is reported at the union.
      context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze);
      context.EnableConcurrentExecution();

      context.RegisterSymbolAction(AnalyzeNamedType, SymbolKind.NamedType);
   }

   private static void AnalyzeNamedType(SymbolAnalysisContext context)
   {
      var type = (INamedTypeSymbol)context.Symbol;

      if (type.TypeKind != TypeKind.Class || type.IsAbstract)
         return;

      bool? supportsClosedTypes = null;

      for (var baseType = type.BaseType; !ReferenceEquals(baseType, null); baseType = baseType.BaseType)
      {
         var union = baseType.OriginalDefinition;

         // The assembly is compared first, because it is cheaper than reading the attributes.
         if (!SymbolEqualityComparer.Default.Equals(union.ContainingAssembly, context.Compilation.Assembly) || !union.HasRegularUnionAttribute())
            continue;

         supportsClosedTypes ??= context.Compilation.SupportsClosedTypes();

         var isNested = type.IsNestedIn(union);
         var isClosed = union.IsClosedRegularUnion(supportsClosedTypes.Value, context.CancellationToken);

         // TTRESG087 of 'ThinktectureRuntimeExtensionsAnalyzer' reports this pair for a class in user code.
         // That analyzer does not analyze generated code, so a class in generated code is checked here.
         if (!context.IsGeneratedCode && isClosed && union.IsGenericType && !isNested)
            continue;

         var emittedCases = FindEmittedCases(union, context.CancellationToken);
         bool isCovered;

         if (!ReferenceEquals(emittedCases, null))
         {
            isCovered = emittedCases.Contains(type.ToFullyQualifiedDisplayString());
         }
         else
         {
            isCovered = isClosed || isNested;
         }

         if (isCovered)
            continue;

         var location = context.IsGeneratedCode
                           ? union.GetTypeIdentifierLocation(context.CancellationToken)
                           : GetUserCodeLocation(type, context.CancellationToken);

         context.ReportDiagnostic(Diagnostic.Create(
                                     DiagnosticsDescriptors.RegularUnionCaseNotCoveredByGeneratedCode,
                                     location,
                                     type.ToMinimallyQualifiedDisplayString(),
                                     union.ToMinimallyQualifiedDisplayString()));
         return;
      }
   }

   private static Location GetUserCodeLocation(INamedTypeSymbol type, CancellationToken cancellationToken)
   {
      var location = type.GetTypeIdentifierLocation(cancellationToken);

      if (location != Location.None)
         return location;

      for (var i = 0; i < type.DeclaringSyntaxReferences.Length; i++)
      {
         if (type.DeclaringSyntaxReferences[i].GetSyntax(cancellationToken) is TypeDeclarationSyntax tds)
            return tds.Identifier.GetLocation();
      }

      return Location.None;
   }

   /// <summary>
   /// Returns the entries of the case list that the source generator emitted, or <c>null</c> when the union has no emitted case list.
   /// The case list is the initializer of the explicit implementation of 'IMetadataOwner.Metadata'; each entry is the text of a 'typeof' expression.
   /// The constructor argument 'typeof(union)' is collected as well, which is harmless, because only classes that derive from the union are looked up.
   /// </summary>
   private static HashSet<string>? FindEmittedCases(INamedTypeSymbol union, CancellationToken cancellationToken)
   {
      var members = union.GetMembers();

      for (var i = 0; i < members.Length; i++)
      {
         if (members[i] is not IPropertySymbol property || !IsMetadataOwnerImplementation(property))
            continue;

         var entries = new HashSet<string>(StringComparer.Ordinal);

         for (var j = 0; j < property.DeclaringSyntaxReferences.Length; j++)
         {
            if (property.DeclaringSyntaxReferences[j].GetSyntax(cancellationToken) is not PropertyDeclarationSyntax pds
                || ReferenceEquals(pds.Initializer, null))
               continue;

            foreach (var typeOf in pds.Initializer.DescendantNodes().OfType<TypeOfExpressionSyntax>())
            {
               entries.Add(typeOf.Type.ToString());
            }
         }

         return entries;
      }

      return null;
   }

   private static bool IsMetadataOwnerImplementation(IPropertySymbol property)
   {
      for (var i = 0; i < property.ExplicitInterfaceImplementations.Length; i++)
      {
         var implemented = property.ExplicitInterfaceImplementations[i];

         if (implemented.Name == _METADATA_PROPERTY_NAME
             && implemented.ContainingType.ToDisplayString() == _METADATA_OWNER_TYPE_NAME)
            return true;
      }

      return false;
   }
}
