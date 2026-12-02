using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Thinktecture.CodeAnalysis.RegularUnions;

/// <summary>
/// Finds the cases of closed regular unions that are not nested in the union type ("outside cases").
/// Stage 2 (<see cref="FindCandidates"/>) works on names only; stage 3 (<see cref="FindOutsideCases"/>) confirms the candidates with the compilation.
/// </summary>
public static class RegularUnionCaseDiscovery
{
   public static RegularUnionCaseCandidates FindCandidates(
      ImmutableArray<RegularUnionSyntaxTreeSummary> summaries,
      ImmutableArray<RegularUnionDiscoverySeed> seeds,
      CancellationToken cancellationToken)
   {
      if (seeds.IsDefaultOrEmpty || summaries.IsDefaultOrEmpty)
         return RegularUnionCaseCandidates.Empty;

      var names = new HashSet<string>(StringComparer.Ordinal);
      var seededKeys = new HashSet<string>(StringComparer.Ordinal);

      for (var i = 0; i < seeds.Length; i++)
      {
         var seed = seeds[i];
         seededKeys.Add(seed.UnionKey);
         names.Add(seed.UnionName);

         for (var j = 0; j < seed.NestedTypeNames.Length; j++)
         {
            names.Add(seed.NestedTypeNames[j]);
         }
      }

      var classes = new List<(RegularUnionSyntaxTreeSummary Summary, RegularUnionSyntaxTreeClass Class)>();
      var aliases = new List<RegularUnionSyntaxTreeAlias>();

      for (var i = 0; i < summaries.Length; i++)
      {
         var summary = summaries[i];

         for (var j = 0; j < summary.Classes.Length; j++)
         {
            classes.Add((summary, summary.Classes[j]));
         }

         aliases.AddRange(summary.Aliases);
      }

      var isCandidate = new bool[classes.Count];
      var candidates = new HashSet<RegularUnionCaseCandidate>();
      bool changed;

      // Fixed point over names: a base name is a seed name, the name of a candidate, or an alias of such a name.
      do
      {
         cancellationToken.ThrowIfCancellationRequested();
         changed = false;

         for (var i = 0; i < aliases.Count; i++)
         {
            var alias = aliases[i];

            if (names.Contains(alias.TargetName) && names.Add(alias.Alias))
               changed = true;
         }

         for (var i = 0; i < classes.Count; i++)
         {
            if (isCandidate[i])
               continue;

            var (summary, cls) = classes[i];

            if (!names.Contains(cls.BaseName))
               continue;

            isCandidate[i] = true;
            candidates.Add(cls.IsFileLocal
                              ? new RegularUnionCaseCandidate(cls.MetadataName, true, summary.FilePath, cls.SpanStart, cls.Name)
                              : new RegularUnionCaseCandidate(cls.MetadataName, false, null, -1, null));

            if (names.Add(cls.Name))
               changed = true;
         }
      }
      while (changed);

      if (candidates.Count == 0)
         return RegularUnionCaseCandidates.Empty;

      var sortedCandidates = candidates.ToList();
      sortedCandidates.Sort(CompareCandidates);

      var sortedKeys = seededKeys.ToList();
      sortedKeys.Sort(StringComparer.Ordinal);

      return new RegularUnionCaseCandidates([.. sortedCandidates], [.. sortedKeys]);
   }

   private static int CompareCandidates(RegularUnionCaseCandidate x, RegularUnionCaseCandidate y)
   {
      var result = String.CompareOrdinal(x.MetadataName, y.MetadataName);

      if (result != 0)
         return result;

      result = String.CompareOrdinal(x.FilePath, y.FilePath);

      return result != 0 ? result : x.SpanStart.CompareTo(y.SpanStart);
   }

   /// <summary>
   /// Resolves the candidates in the compilation and returns, per seeded union, the classes that derive from the union and are not nested in it.
   /// </summary>
   public static Dictionary<INamedTypeSymbol, List<INamedTypeSymbol>> FindOutsideCases(
      RegularUnionCaseCandidates candidates,
      Compilation compilation,
      CancellationToken cancellationToken)
   {
      var outsideCasesPerUnion = new Dictionary<INamedTypeSymbol, List<INamedTypeSymbol>>(SymbolEqualityComparer.Default);

      if (candidates.Candidates.IsDefaultOrEmpty)
         return outsideCasesPerUnion;

      var seededKeys = new HashSet<string>(candidates.SeededKeys, StringComparer.Ordinal);
      var processedClasses = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

      for (var i = 0; i < candidates.Candidates.Length; i++)
      {
         cancellationToken.ThrowIfCancellationRequested();

         var candidate = candidates.Candidates[i];

         if (candidate.IsFileLocal)
         {
            // The metadata name of a file-local type contains a checksum of the file path, so the type is resolved through its declaration.
            foreach (var tree in compilation.SyntaxTrees)
            {
               if (tree.FilePath != candidate.FilePath)
                  continue;

               var type = ResolveFileLocalType(compilation, tree, candidate, cancellationToken);

               if (!ReferenceEquals(type, null) && processedClasses.Add(type))
                  AddOutsideCase(compilation, type, seededKeys, outsideCasesPerUnion);
            }
         }
         else
         {
            // 'Compilation.GetTypeByMetadataName' returns null when a referenced assembly declares a type with the same name.
            var type = compilation.Assembly.GetTypeByMetadataName(candidate.MetadataName);

            if (!ReferenceEquals(type, null) && processedClasses.Add(type))
               AddOutsideCase(compilation, type, seededKeys, outsideCasesPerUnion);
         }
      }

      return outsideCasesPerUnion;
   }

   private static INamedTypeSymbol? ResolveFileLocalType(
      Compilation compilation,
      SyntaxTree tree,
      RegularUnionCaseCandidate candidate,
      CancellationToken cancellationToken)
   {
      var root = tree.GetRoot(cancellationToken);

      if (candidate.SpanStart < 0 || candidate.SpanStart >= root.FullSpan.End)
         return null;

      var token = root.FindToken(candidate.SpanStart);

      if (!token.IsKind(SyntaxKind.IdentifierToken)
          || token.ValueText != candidate.Name
          || token.Parent is not TypeDeclarationSyntax typeDeclaration
          || typeDeclaration.Identifier != token)
         return null;

      return compilation.GetSemanticModel(tree).GetDeclaredSymbol(typeDeclaration, cancellationToken);
   }

   private static void AddOutsideCase(
      Compilation compilation,
      INamedTypeSymbol type,
      HashSet<string> seededKeys,
      Dictionary<INamedTypeSymbol, List<INamedTypeSymbol>> outsideCasesPerUnion)
   {
      if (type.TypeKind != TypeKind.Class)
         return;

      for (var baseType = type.BaseType; !ReferenceEquals(baseType, null); baseType = baseType.BaseType)
      {
         var baseDefinition = baseType.OriginalDefinition;

         if (!SymbolEqualityComparer.Default.Equals(baseDefinition.ContainingAssembly, compilation.Assembly))
            continue;

         if (!seededKeys.Contains(baseDefinition.ToFullyQualifiedDisplayString()))
            continue;

         if (type.IsNestedIn(baseDefinition))
            continue;

         if (!outsideCasesPerUnion.TryGetValue(baseDefinition, out var outsideCases))
         {
            outsideCases = [];
            outsideCasesPerUnion.Add(baseDefinition, outsideCases);
         }

         outsideCases.Add(type);
      }
   }
}

/// <summary>
/// A closed, non-generic regular union for the discovery of its outside cases.
/// </summary>
public sealed class RegularUnionDiscoverySeed : IEquatable<RegularUnionDiscoverySeed>
{
   /// <summary>
   /// The fully qualified name of the union (<c>TypeFullyQualified</c>).
   /// </summary>
   public string UnionKey { get; }

   public string UnionName { get; }

   /// <summary>
   /// The simple names of all types nested in the union that derive from it.
   /// </summary>
   public ImmutableArray<string> NestedTypeNames { get; }

   public RegularUnionDiscoverySeed(string unionKey, string unionName, ImmutableArray<string> nestedTypeNames)
   {
      UnionKey = unionKey;
      UnionName = unionName;
      NestedTypeNames = nestedTypeNames;
   }

   public override bool Equals(object? obj)
   {
      return Equals(obj as RegularUnionDiscoverySeed);
   }

   public bool Equals(RegularUnionDiscoverySeed? other)
   {
      if (ReferenceEquals(other, null))
         return false;

      if (ReferenceEquals(this, other))
         return true;

      return UnionKey == other.UnionKey
             && UnionName == other.UnionName
             && NestedTypeNames.SequenceEqual(other.NestedTypeNames);
   }

   public override int GetHashCode()
   {
      unchecked
      {
         var hashCode = UnionKey.GetHashCode();
         hashCode = (hashCode * 397) ^ UnionName.GetHashCode();
         hashCode = (hashCode * 397) ^ NestedTypeNames.ComputeHashCode(StringComparer.Ordinal);

         return hashCode;
      }
   }
}

/// <summary>
/// A class that may be an outside case. A class that is not file-local is identified by its metadata name alone,
/// so that a partial class with several declarations is one candidate. A file-local class keeps its file path, the position of its identifier and its name.
/// </summary>
public readonly record struct RegularUnionCaseCandidate(string MetadataName, bool IsFileLocal, string? FilePath, int SpanStart, string? Name);

/// <summary>
/// The result of stage 2: the candidates, sorted ordinally, and the keys of all seeded unions.
/// </summary>
public sealed class RegularUnionCaseCandidates : IEquatable<RegularUnionCaseCandidates>
{
   public static readonly RegularUnionCaseCandidates Empty = new([], []);

   public ImmutableArray<RegularUnionCaseCandidate> Candidates { get; }
   public ImmutableArray<string> SeededKeys { get; }

   public RegularUnionCaseCandidates(
      ImmutableArray<RegularUnionCaseCandidate> candidates,
      ImmutableArray<string> seededKeys)
   {
      Candidates = candidates;
      SeededKeys = seededKeys;
   }

   public override bool Equals(object? obj)
   {
      return Equals(obj as RegularUnionCaseCandidates);
   }

   public bool Equals(RegularUnionCaseCandidates? other)
   {
      if (ReferenceEquals(other, null))
         return false;

      if (ReferenceEquals(this, other))
         return true;

      return Candidates.SequenceEqual(other.Candidates)
             && SeededKeys.SequenceEqual(other.SeededKeys);
   }

   public override int GetHashCode()
   {
      unchecked
      {
         var hashCode = Candidates.ComputeHashCode(EqualityComparer<RegularUnionCaseCandidate>.Default);
         hashCode = (hashCode * 397) ^ SeededKeys.ComputeHashCode(StringComparer.Ordinal);

         return hashCode;
      }
   }
}
