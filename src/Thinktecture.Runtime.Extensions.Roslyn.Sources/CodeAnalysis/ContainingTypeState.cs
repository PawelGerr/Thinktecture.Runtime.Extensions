namespace Thinktecture.CodeAnalysis;

public sealed class ContainingTypeState
   : IEquatable<ContainingTypeState>,
     IHasGenerics,
     IHashCodeComputable
{
   public string Name { get; }
   public bool IsReferenceType { get; }
   public bool IsRecord { get; }
   public bool IsInterface { get; }

   // True for a C# 15 'union' declaration only. A Thinktecture union is a class or a struct, so the value is false for it.
   public bool IsUnionDeclaration { get; }

   public ImmutableArray<GenericTypeParameterState> GenericParameters { get; }

   public ContainingTypeState(
      string name,
      bool isReferenceType,
      bool isRecord,
      bool isInterface,
      ImmutableArray<GenericTypeParameterState> genericParameters,
      bool isUnionDeclaration)
   {
      Name = name;
      IsReferenceType = isReferenceType;
      IsRecord = isRecord;
      IsInterface = isInterface;
      GenericParameters = genericParameters;
      IsUnionDeclaration = isUnionDeclaration;
   }

   public bool Equals(ContainingTypeState? other)
   {
      if (ReferenceEquals(other, null))
         return false;

      if (ReferenceEquals(this, other))
         return true;

      return Name == other.Name
             && IsReferenceType == other.IsReferenceType
             && IsRecord == other.IsRecord
             && IsInterface == other.IsInterface
             && IsUnionDeclaration == other.IsUnionDeclaration
             && GenericParameters.SequenceEqual(other.GenericParameters);
   }

   public override bool Equals(object? obj)
   {
      return obj is ContainingTypeState other && Equals(other);
   }

   public override int GetHashCode()
   {
      unchecked
      {
         var hashCode = Name.GetHashCode();
         hashCode = (hashCode * 397) ^ IsReferenceType.GetHashCode();
         hashCode = (hashCode * 397) ^ IsRecord.GetHashCode();
         hashCode = (hashCode * 397) ^ IsInterface.GetHashCode();
         hashCode = (hashCode * 397) ^ IsUnionDeclaration.GetHashCode();
         hashCode = (hashCode * 397) ^ GenericParameters.ComputeHashCode();

         return hashCode;
      }
   }
}
