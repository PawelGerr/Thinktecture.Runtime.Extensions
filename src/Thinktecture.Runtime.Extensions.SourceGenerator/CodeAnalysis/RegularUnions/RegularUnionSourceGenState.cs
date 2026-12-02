namespace Thinktecture.CodeAnalysis.RegularUnions;

public sealed class RegularUnionSourceGenState
   : IEquatable<RegularUnionSourceGenState>,
     ITypeFullyQualified,
     ITypeKindInformation,
     IHasGenerics,
     INamespaceAndName,
     IHashCodeComputable
{
   public string? Namespace { get; }
   public string Name { get; }
   public string TypeFullyQualified { get; }
   public string TypeDefinitionFullyQualified { get; }
   public bool IsRecord { get; }
   public bool HasNonDefaultConstructor { get; }

   // True when the declarations of the user make the type abstract: with 'abstract' or with 'closed' (C# 15, implicitly abstract).
   // The generated part must not repeat 'abstract' on a closed type (CS9384).
   public bool IsAbstract { get; }

   // True when the compiler accepts 'closed' in the compilation of the type (C# 15 and 'IsClosedTypeAttribute').
   public bool IsClosedSupported { get; }

   // True when at least one case is not nested in the union type. The generated constructor is then 'private protected'.
   public bool HasOutsideCases { get; }

   public bool IsTypeParameter => false;
   public bool IsReferenceType => true;
   public bool IsValueType => false;

   public ImmutableArray<GenericTypeParameterState> GenericParameters { get; }
   public ImmutableArray<ContainingTypeState> ContainingTypes { get; }
   public ImmutableArray<RegularUnionTypeMemberState> TypeMembers { get; }
   public RegularUnionSettings Settings { get; }

   public int NumberOfGenerics => GenericParameters.Length;

   public RegularUnionSourceGenState(
      INamedTypeSymbol type,
      ImmutableArray<ContainingTypeState> containingTypes,
      ImmutableArray<RegularUnionTypeMemberState> typeMembers,
      RegularUnionSettings settings,
      bool isClosedSupported,
      bool hasOutsideCases)
   {
      Name = type.Name;
      Namespace = type.ContainingNamespace?.IsGlobalNamespace == true ? null : type.ContainingNamespace?.ToString();
      TypeFullyQualified = type.ToFullyQualifiedDisplayString();
      TypeDefinitionFullyQualified = type.GetGenericTypeDefinition().ToFullyQualifiedDisplayString();
      HasNonDefaultConstructor = !type.Constructors.IsDefaultOrEmpty && type.Constructors.Any(c => !c.IsImplicitlyDeclared);
      ContainingTypes = containingTypes;
      GenericParameters = type.GetGenericTypeParameters();

      IsRecord = type.IsRecord;
      IsAbstract = type.IsAbstract;
      IsClosedSupported = isClosedSupported;
      HasOutsideCases = hasOutsideCases;
      TypeMembers = typeMembers;
      Settings = settings;
   }

   public override bool Equals(object? obj)
   {
      return Equals(obj as RegularUnionSourceGenState);
   }

   public bool Equals(RegularUnionSourceGenState? other)
   {
      if (ReferenceEquals(other, null))
         return false;
      if (ReferenceEquals(this, other))
         return true;

      return TypeFullyQualified == other.TypeFullyQualified
             && IsRecord == other.IsRecord
             && IsAbstract == other.IsAbstract
             && IsClosedSupported == other.IsClosedSupported
             && HasOutsideCases == other.HasOutsideCases
             && HasNonDefaultConstructor == other.HasNonDefaultConstructor
             && Settings.Equals(other.Settings)
             && GenericParameters.SequenceEqual(other.GenericParameters)
             && ContainingTypes.SequenceEqual(other.ContainingTypes)
             && TypeMembers.SequenceEqual(other.TypeMembers);
   }

   public override int GetHashCode()
   {
      unchecked
      {
         var hashCode = TypeFullyQualified.GetHashCode();
         hashCode = (hashCode * 397) ^ IsRecord.GetHashCode();
         hashCode = (hashCode * 397) ^ IsAbstract.GetHashCode();
         hashCode = (hashCode * 397) ^ IsClosedSupported.GetHashCode();
         hashCode = (hashCode * 397) ^ HasOutsideCases.GetHashCode();
         hashCode = (hashCode * 397) ^ HasNonDefaultConstructor.GetHashCode();
         hashCode = (hashCode * 397) ^ Settings.GetHashCode();
         hashCode = (hashCode * 397) ^ GenericParameters.ComputeHashCode();
         hashCode = (hashCode * 397) ^ ContainingTypes.ComputeHashCode();
         hashCode = (hashCode * 397) ^ TypeMembers.ComputeHashCode();

         return hashCode;
      }
   }
}
