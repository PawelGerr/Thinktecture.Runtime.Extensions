namespace Thinktecture.CodeAnalysis.RegularUnions;

public sealed class RegularUnionTypeMemberState : IEquatable<RegularUnionTypeMemberState>, ITypeFullyQualified, IHashCodeComputable
{
   public string TypeFullyQualified { get; }
   public string TypeDefinitionFullyQualified { get; }
   public string Name { get; }
   public bool IsAbstract { get; }

   // True for a union case without 'abstract' and without 'closed' that has its own regular union attribute and subtypes in the case list: only its own generated part makes it abstract.
   public bool IsAbstractByGeneratedPart { get; }

   // The number of containing types that the parameter name of Switch/Map leaves out: the containers of the union plus the union itself when the case is nested in the union, otherwise 0.
   public int UnionPrefixLength { get; }

   public bool IsInterface { get; }
   public Accessibility DeclaredAccessibility { get; }
   public SpecialType SpecialType { get; }
   public bool HasRequiredMembers { get; }
   public string BaseTypeFullyQualified { get; }
   public string BaseTypeDefinitionFullyQualified { get; }
   public ImmutableArray<DefaultMemberState> UniqueSingleArgumentConstructors { get; }
   public ImmutableArray<ContainingTypeState> ContainingTypes { get; }

   public RegularUnionTypeMemberState(
      INamedTypeSymbol type,
      ImmutableArray<ContainingTypeState> containingTypes,
      INamedTypeSymbol typeDefinition,
      ImmutableArray<DefaultMemberState> uniqueSingleArgumentConstructors,
      int unionPrefixLength,
      bool isAbstractByGeneratedPart)
   {
      Name = type.Name;
      TypeFullyQualified = type.ToFullyQualifiedDisplayString();
      TypeDefinitionFullyQualified = typeDefinition.ToFullyQualifiedDisplayString();

      // The base type is never null here: every case derives from the union, and the transform reports
      // TTRESG098 before constructing this state if it ever were null.
      var baseType = type.BaseType!;

      BaseTypeFullyQualified = baseType.ToFullyQualifiedDisplayString();
      BaseTypeDefinitionFullyQualified = baseType.GetGenericTypeDefinition().ToFullyQualifiedDisplayString();
      IsAbstract = type.IsAbstract;
      IsAbstractByGeneratedPart = isAbstractByGeneratedPart;
      UnionPrefixLength = unionPrefixLength;
      IsInterface = type.TypeKind == TypeKind.Interface;
      DeclaredAccessibility = type.DeclaredAccessibility;
      SpecialType = type.SpecialType;
      UniqueSingleArgumentConstructors = uniqueSingleArgumentConstructors;
      HasRequiredMembers = type.HasRequiredMembers();

      ContainingTypes = containingTypes;
   }

   public override bool Equals(object? obj)
   {
      return Equals(obj as RegularUnionTypeMemberState);
   }

   public bool Equals(RegularUnionTypeMemberState? other)
   {
      if (ReferenceEquals(other, null))
         return false;
      if (ReferenceEquals(this, other))
         return true;

      return TypeFullyQualified == other.TypeFullyQualified
             && BaseTypeFullyQualified == other.BaseTypeFullyQualified
             && IsAbstract == other.IsAbstract
             && IsAbstractByGeneratedPart == other.IsAbstractByGeneratedPart
             && UnionPrefixLength == other.UnionPrefixLength
             && IsInterface == other.IsInterface
             && DeclaredAccessibility == other.DeclaredAccessibility
             && SpecialType == other.SpecialType
             && HasRequiredMembers == other.HasRequiredMembers
             && UniqueSingleArgumentConstructors.SequenceEqual(other.UniqueSingleArgumentConstructors)
             && ContainingTypes.SequenceEqual(other.ContainingTypes);
   }

   public override int GetHashCode()
   {
      unchecked
      {
         var hashCode = TypeFullyQualified.GetHashCode();
         hashCode = (hashCode * 397) ^ BaseTypeFullyQualified.GetHashCode();
         hashCode = (hashCode * 397) ^ IsAbstract.GetHashCode();
         hashCode = (hashCode * 397) ^ IsAbstractByGeneratedPart.GetHashCode();
         hashCode = (hashCode * 397) ^ UnionPrefixLength;
         hashCode = (hashCode * 397) ^ IsInterface.GetHashCode();
         hashCode = (hashCode * 397) ^ (int)DeclaredAccessibility;
         hashCode = (hashCode * 397) ^ (int)SpecialType;
         hashCode = (hashCode * 397) ^ HasRequiredMembers.GetHashCode();
         hashCode = (hashCode * 397) ^ UniqueSingleArgumentConstructors.ComputeHashCode();
         hashCode = (hashCode * 397) ^ ContainingTypes.ComputeHashCode();

         return hashCode;
      }
   }
}
