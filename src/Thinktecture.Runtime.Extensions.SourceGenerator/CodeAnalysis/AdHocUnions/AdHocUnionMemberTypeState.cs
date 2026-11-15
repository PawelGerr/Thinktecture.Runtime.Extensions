namespace Thinktecture.CodeAnalysis.AdHocUnions;

public sealed class AdHocUnionMemberTypeState
   : IEquatable<AdHocUnionMemberTypeState>,
     IMemberState,
     ITypeMinimallyQualified
{
   public string TypeFullyQualified { get; }
   public string TypeMinimallyQualified { get; }
   public string Name { get; }
   public bool IsReferenceType { get; }
   public bool IsValueType { get; }
   public NullableAnnotation NullableAnnotation { get; }
   public bool IsNullableStruct { get; }
   public SpecialType SpecialType { get; }
   public bool IsInterface { get; }
   public int TypeDuplicateCounter { get; }

   public ArgumentName ArgumentName { get; }
   public BackingFieldName BackingFieldName { get; }
   public AdHocUnionMemberTypeSetting Setting { get; }

   public bool IsRecord => false;
   public bool IsTypeParameter { get; }

   /// <summary>
   /// Whether the method <c>TryGetValue</c> of the non-boxing access pattern of a C# 15 union is generated for this member.
   /// </summary>
   public bool GenerateTryGetValue { get; }

   public AdHocUnionMemberTypeState(
      string name,
      string defaultName,
      int typeDuplicateCounter,
      ITypedMemberState typeState,
      AdHocUnionMemberTypeSetting setting,
      bool generateTryGetValue)
   {
      Name = name;
      ArgumentName = ArgumentName.Create(Name);

      var backingFieldName = typeDuplicateCounter == 0 ? Name : defaultName;
      BackingFieldName = BackingFieldName.Create(backingFieldName, Name);

      TypeDuplicateCounter = typeDuplicateCounter;
      TypeFullyQualified = typeState.TypeFullyQualified;
      TypeMinimallyQualified = typeState.TypeMinimallyQualified;
      IsReferenceType = typeState.IsReferenceType;
      IsValueType = typeState.IsValueType;
      NullableAnnotation = typeState.NullableAnnotation;
      IsNullableStruct = typeState.IsNullableStruct;
      SpecialType = typeState.SpecialType;
      IsInterface = typeState.TypeKind == TypeKind.Interface;
      IsTypeParameter = typeState.IsTypeParameter;
      Setting = setting;
      GenerateTryGetValue = generateTryGetValue;
   }

   public override bool Equals(object? obj)
   {
      return obj is AdHocUnionMemberTypeState other && Equals(other);
   }

   public bool Equals(AdHocUnionMemberTypeState? other)
   {
      if (ReferenceEquals(other, null))
         return false;
      if (ReferenceEquals(this, other))
         return true;

      return TypeFullyQualified == other.TypeFullyQualified
             && IsReferenceType == other.IsReferenceType
             && IsValueType == other.IsValueType
             && SpecialType == other.SpecialType
             && IsInterface == other.IsInterface
             && IsTypeParameter == other.IsTypeParameter
             && TypeDuplicateCounter == other.TypeDuplicateCounter
             && GenerateTryGetValue == other.GenerateTryGetValue
             && Setting.Equals(other.Setting);
   }

   public override int GetHashCode()
   {
      unchecked
      {
         var hashCode = TypeFullyQualified.GetHashCode();
         hashCode = (hashCode * 397) ^ IsReferenceType.GetHashCode();
         hashCode = (hashCode * 397) ^ IsValueType.GetHashCode();
         hashCode = (hashCode * 397) ^ (int)SpecialType;
         hashCode = (hashCode * 397) ^ IsInterface.GetHashCode();
         hashCode = (hashCode * 397) ^ IsTypeParameter.GetHashCode();
         hashCode = (hashCode * 397) ^ TypeDuplicateCounter;
         hashCode = (hashCode * 397) ^ GenerateTryGetValue.GetHashCode();
         hashCode = (hashCode * 397) ^ Setting.GetHashCode();

         return hashCode;
      }
   }
}
