using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Thinktecture.CodeAnalysis.RegularUnions;

/// <summary>
/// The classes with a base list and the alias directives of one syntax tree. The summary is built from syntax only,
/// so that an edit of one file creates a new summary for this file only.
/// </summary>
public sealed class RegularUnionSyntaxTreeSummary : IEquatable<RegularUnionSyntaxTreeSummary>
{
   public string FilePath { get; }
   public ImmutableArray<RegularUnionSyntaxTreeClass> Classes { get; }
   public ImmutableArray<RegularUnionSyntaxTreeAlias> Aliases { get; }

   private RegularUnionSyntaxTreeSummary(
      string filePath,
      ImmutableArray<RegularUnionSyntaxTreeClass> classes,
      ImmutableArray<RegularUnionSyntaxTreeAlias> aliases)
   {
      FilePath = filePath;
      Classes = classes;
      Aliases = aliases;
   }

   public static RegularUnionSyntaxTreeSummary Create(SyntaxTree tree, CancellationToken cancellationToken)
   {
      var builders = new Builders();

      if (tree.GetRoot(cancellationToken) is CompilationUnitSyntax compilationUnit)
      {
         AddAliases(compilationUnit.Usings, builders);
         AddMembers(compilationUnit.Members, String.Empty, null, false, builders, cancellationToken);
      }

      return new RegularUnionSyntaxTreeSummary(tree.FilePath,
                                               builders.Classes?.ToImmutable() ?? [],
                                               builders.Aliases?.ToImmutable() ?? []);
   }

   // Only namespaces and type declarations are visited. Method bodies are never visited.
   private static void AddMembers(
      SyntaxList<MemberDeclarationSyntax> members,
      string @namespace,
      string? containingTypeMetadataName,
      bool isInFileLocalType,
      Builders builders,
      CancellationToken cancellationToken)
   {
      for (var i = 0; i < members.Count; i++)
      {
         cancellationToken.ThrowIfCancellationRequested();

         switch (members[i])
         {
            case BaseNamespaceDeclarationSyntax namespaceDeclaration:
            {
               AddAliases(namespaceDeclaration.Usings, builders);

               var namespaceName = GetNamespaceName(namespaceDeclaration.Name);
               var fullNamespace = @namespace.Length == 0 ? namespaceName : @namespace + "." + namespaceName;

               AddMembers(namespaceDeclaration.Members, fullNamespace, null, false, builders, cancellationToken);
               break;
            }
            case TypeDeclarationSyntax typeDeclaration:
            {
               var arity = typeDeclaration.TypeParameterList?.Parameters.Count ?? 0;
               var typeMetadataName = arity == 0 ? typeDeclaration.Identifier.ValueText : typeDeclaration.Identifier.ValueText + "`" + arity;

               var metadataName = !ReferenceEquals(containingTypeMetadataName, null)
                                     ? containingTypeMetadataName + "+" + typeMetadataName
                                     : @namespace.Length == 0
                                        ? typeMetadataName
                                        : @namespace + "." + typeMetadataName;

               var isFileLocal = isInFileLocalType || HasFileModifier(typeDeclaration);

               if ((typeDeclaration.IsKind(SyntaxKind.ClassDeclaration) || typeDeclaration.IsKind(SyntaxKind.RecordDeclaration))
                   && typeDeclaration.BaseList is { Types.Count: > 0 } baseList
                   && TryGetRightmostIdentifier(baseList.Types[0].Type, out var baseName))
               {
                  (builders.Classes ??= ImmutableArray.CreateBuilder<RegularUnionSyntaxTreeClass>())
                     .Add(new RegularUnionSyntaxTreeClass(metadataName,
                                                          typeDeclaration.Identifier.ValueText,
                                                          baseName,
                                                          isFileLocal,
                                                          isFileLocal ? typeDeclaration.Identifier.SpanStart : -1));
               }

               AddMembers(typeDeclaration.Members, @namespace, metadataName, isFileLocal, builders, cancellationToken);
               break;
            }
         }
      }
   }

   private static void AddAliases(SyntaxList<UsingDirectiveSyntax> usings, Builders builders)
   {
      for (var i = 0; i < usings.Count; i++)
      {
         var usingDirective = usings[i];

         if (ReferenceEquals(usingDirective.Alias, null))
            continue;

         if (!TryGetRightmostIdentifier(usingDirective.NamespaceOrType, out var targetName))
            continue;

         (builders.Aliases ??= ImmutableArray.CreateBuilder<RegularUnionSyntaxTreeAlias>())
            .Add(new RegularUnionSyntaxTreeAlias(usingDirective.Alias.Name.Identifier.ValueText, targetName));
      }
   }

   private static bool HasFileModifier(TypeDeclarationSyntax typeDeclaration)
   {
      for (var i = 0; i < typeDeclaration.Modifiers.Count; i++)
      {
         if (typeDeclaration.Modifiers[i].IsKind(SyntaxKind.FileKeyword))
            return true;
      }

      return false;
   }

   private static bool TryGetRightmostIdentifier(TypeSyntax? type, out string identifier)
   {
      switch (type)
      {
         case QualifiedNameSyntax qualifiedName:
            identifier = qualifiedName.Right.Identifier.ValueText;
            return true;
         case AliasQualifiedNameSyntax aliasQualifiedName:
            identifier = aliasQualifiedName.Name.Identifier.ValueText;
            return true;
         case SimpleNameSyntax simpleName:
            identifier = simpleName.Identifier.ValueText;
            return true;
         default:
            identifier = String.Empty;
            return false;
      }
   }

   private static string GetNamespaceName(NameSyntax name)
   {
      return name switch
      {
         QualifiedNameSyntax qualifiedName => GetNamespaceName(qualifiedName.Left) + "." + qualifiedName.Right.Identifier.ValueText,
         AliasQualifiedNameSyntax aliasQualifiedName => aliasQualifiedName.Name.Identifier.ValueText,
         SimpleNameSyntax simpleName => simpleName.Identifier.ValueText,
         _ => name.ToString()
      };
   }

   public override bool Equals(object? obj)
   {
      return Equals(obj as RegularUnionSyntaxTreeSummary);
   }

   public bool Equals(RegularUnionSyntaxTreeSummary? other)
   {
      if (ReferenceEquals(other, null))
         return false;

      if (ReferenceEquals(this, other))
         return true;

      return FilePath == other.FilePath
             && Classes.SequenceEqual(other.Classes)
             && Aliases.SequenceEqual(other.Aliases);
   }

   public override int GetHashCode()
   {
      unchecked
      {
         var hashCode = FilePath.GetHashCode();
         hashCode = (hashCode * 397) ^ Classes.ComputeHashCode(EqualityComparer<RegularUnionSyntaxTreeClass>.Default);
         hashCode = (hashCode * 397) ^ Aliases.ComputeHashCode(EqualityComparer<RegularUnionSyntaxTreeAlias>.Default);

         return hashCode;
      }
   }

   private sealed class Builders
   {
      public ImmutableArray<RegularUnionSyntaxTreeClass>.Builder? Classes;
      public ImmutableArray<RegularUnionSyntaxTreeAlias>.Builder? Aliases;
   }
}

/// <summary>
/// A class or record class with a base list.
/// </summary>
/// <param name="MetadataName">The namespace, then the containing types and the type joined with '+', each with "`arity" when generic.</param>
/// <param name="Name">The simple name of the type without arity.</param>
/// <param name="BaseName">The rightmost identifier of the first entry of the base list.</param>
/// <param name="IsFileLocal">The type or a containing type has the modifier <c>file</c>.</param>
/// <param name="SpanStart">The position of the identifier for a file-local type, otherwise -1.</param>
public readonly record struct RegularUnionSyntaxTreeClass(string MetadataName, string Name, string BaseName, bool IsFileLocal, int SpanStart);

/// <summary>
/// An alias directive <c>using Alias = X;</c> or <c>global using Alias = X;</c>.
/// </summary>
/// <param name="Alias">The name of the alias.</param>
/// <param name="TargetName">The rightmost identifier of the target.</param>
public readonly record struct RegularUnionSyntaxTreeAlias(string Alias, string TargetName);
