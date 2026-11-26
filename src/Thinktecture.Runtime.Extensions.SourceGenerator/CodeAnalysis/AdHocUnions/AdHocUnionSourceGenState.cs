namespace Thinktecture.CodeAnalysis.AdHocUnions;

public sealed class AdHocUnionSourceGenState
   : ITypeInformation,
     IHasGenerics,
     IEquatable<AdHocUnionSourceGenState>
{
   public string? Namespace { get; }
   public string Name { get; }
   public ImmutableArray<ContainingTypeState> ContainingTypes { get; }

   public string TypeFullyQualified { get; }
   public string TypeMinimallyQualified { get; }
   public bool IsReferenceType { get; }
   public bool IsValueType { get; }
   public bool IsRefStruct { get; }
   public bool IsEqualWithReferenceEquality => false;

   public bool IsNullableStruct => false;
   public NullableAnnotation NullableAnnotation => NullableAnnotation.NotAnnotated;
   public bool IsRecord => false;
   public bool IsTypeParameter => false;
   public bool DisallowsDefaultValue => Settings.DefaultValueHandling != UnionDefaultValueHandling.MapToFirstMember;
   public int NumberOfGenerics => GenericParameters.Length;

   public ImmutableArray<GenericTypeParameterState> GenericParameters { get; }
   public ImmutableArray<AdHocUnionMemberTypeState> MemberTypes { get; }
   public AdHocUnionSettings Settings { get; }
   public AttributeInfo AttributeInfo { get; }

   /// <summary>
   /// Whether the property <c>HasValue</c> of the non-boxing access pattern of a C# 15 union is generated.
   /// </summary>
   public bool GenerateHasValue { get; }

   /// <summary>
   /// Whether the generated part carries the attribute <c>System.Runtime.CompilerServices.UnionAttribute</c>,
   /// which makes the ad hoc union a C# 15 union.
   /// </summary>
   public bool EmitCompilerUnionAttribute { get; }

   public AdHocUnionSourceGenState(
      INamedTypeSymbol type,
      ImmutableArray<ContainingTypeState> containingTypes,
      ImmutableArray<AdHocUnionMemberTypeState> memberTypes,
      AdHocUnionSettings settings,
      AttributeInfo attributeInfo,
      bool generateHasValue,
      bool emitCompilerUnionAttribute)
   {
      MemberTypes = memberTypes;
      Settings = settings;
      AttributeInfo = attributeInfo;
      GenerateHasValue = generateHasValue;
      EmitCompilerUnionAttribute = emitCompilerUnionAttribute;
      Name = type.Name;
      Namespace = type.ContainingNamespace?.IsGlobalNamespace == true ? null : type.ContainingNamespace?.ToString();
      ContainingTypes = containingTypes;
      GenericParameters = type.GetGenericTypeParameters();
      TypeFullyQualified = type.ToFullyQualifiedDisplayString();
      TypeMinimallyQualified = type.ToMinimallyQualifiedDisplayString();
      IsReferenceType = type.IsReferenceType;
      IsValueType = type.IsValueType;
      IsRefStruct = type is { IsRefLikeType: true, IsReferenceType: false };
   }

   public override bool Equals(object? obj)
   {
      return obj is AdHocUnionSourceGenState other && Equals(other);
   }

   public bool Equals(AdHocUnionSourceGenState? other)
   {
      if (ReferenceEquals(other, null))
         return false;
      if (ReferenceEquals(this, other))
         return true;

      return TypeFullyQualified == other.TypeFullyQualified
             && IsReferenceType == other.IsReferenceType
             && IsValueType == other.IsValueType
             && IsRefStruct == other.IsRefStruct
             && GenerateHasValue == other.GenerateHasValue
             && EmitCompilerUnionAttribute == other.EmitCompilerUnionAttribute
             && Settings.Equals(other.Settings)
             && AttributeInfo.Equals(other.AttributeInfo)
             && MemberTypes.SequenceEqual(other.MemberTypes)
             && ContainingTypes.SequenceEqual(other.ContainingTypes)
             && GenericParameters.SequenceEqual(other.GenericParameters);
   }

   public override int GetHashCode()
   {
      unchecked
      {
         var hashCode = TypeFullyQualified.GetHashCode();
         hashCode = (hashCode * 397) ^ IsReferenceType.GetHashCode();
         hashCode = (hashCode * 397) ^ IsValueType.GetHashCode();
         hashCode = (hashCode * 397) ^ IsRefStruct.GetHashCode();
         hashCode = (hashCode * 397) ^ GenerateHasValue.GetHashCode();
         hashCode = (hashCode * 397) ^ EmitCompilerUnionAttribute.GetHashCode();
         hashCode = (hashCode * 397) ^ Settings.GetHashCode();
         hashCode = (hashCode * 397) ^ AttributeInfo.GetHashCode();
         hashCode = (hashCode * 397) ^ MemberTypes.ComputeHashCode();
         hashCode = (hashCode * 397) ^ ContainingTypes.ComputeHashCode();
         hashCode = (hashCode * 397) ^ GenericParameters.ComputeHashCode();

         return hashCode;
      }
   }
}
