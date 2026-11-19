namespace Thinktecture.CodeAnalysis.RegularUnions;

public sealed class RegularUnionTypeMemberState : IEquatable<RegularUnionTypeMemberState>, ITypeFullyQualified, IHashCodeComputable
{
   public string TypeFullyQualified { get; }
   public string TypeDefinitionFullyQualified { get; }
   public string Name { get; }
   public bool IsAbstract { get; }

   // True for a nested union without 'abstract' and without 'closed': only its own generated part makes it abstract.
   public bool IsAbstractByGeneratedPart { get; }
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
      ImmutableArray<DefaultMemberState> uniqueSingleArgumentConstructors)
   {
      Name = type.Name;
      TypeFullyQualified = type.ToFullyQualifiedDisplayString();
      TypeDefinitionFullyQualified = typeDefinition.ToFullyQualifiedDisplayString();

      // The base type is never null here: FindDerivedInnerTypes only returns types that are derived from
      // the union, and the transform reports TTRESG098 before constructing this state if it ever were null.
      var baseType = type.BaseType!;

      BaseTypeFullyQualified = baseType.ToFullyQualifiedDisplayString();
      BaseTypeDefinitionFullyQualified = baseType.GetGenericTypeDefinition().ToFullyQualifiedDisplayString();
      IsAbstract = type.IsAbstract;
      IsAbstractByGeneratedPart = !type.IsAbstract
                                  && type.GetAttributes().Any(static a => a.AttributeClass.IsRegularUnionAttribute())
                                  && type.FindDerivedInnerTypes().Count > 0;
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
