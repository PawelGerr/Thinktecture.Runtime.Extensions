namespace Thinktecture.CodeAnalysis.ValueObjects;

public sealed class AllValueObjectSettings : IEquatable<AllValueObjectSettings>, IKeyMemberSettings
{
   public AccessModifier KeyMemberAccessModifier { get; }
   public MemberKind KeyMemberKind { get; }
   public string KeyMemberName { get; }
   public bool SkipKeyMember { get; }
   public bool SkipFactoryMethods { get; }
   public AccessModifier ConstructorAccessModifier { get; }
   public string CreateFactoryMethodName { get; }
   public string TryCreateFactoryMethodName { get; }
   public bool EmptyStringInFactoryMethodsYieldsNull { get; }
   public bool NullInFactoryMethodsYieldsNull { get; }
   public bool SkipIComparable { get; }
   public bool SkipIParsable { get; }
   public bool SkipISpanParsable { get; }
   public bool SkipIFormattable { get; }
   public bool SkipEqualityComparison { get; }
   public bool SkipToString { get; }
   public OperatorsGeneration AdditionOperators { get; }
   public OperatorsGeneration SubtractionOperators { get; }
   public OperatorsGeneration MultiplyOperators { get; }
   public OperatorsGeneration DivisionOperators { get; }
   public OperatorsGeneration ComparisonOperators { get; }
   public OperatorsGeneration EqualityComparisonOperators { get; }
   public string DefaultInstancePropertyName { get; }
   public bool AllowDefaultStructs { get; }
   public ConversionOperatorsGeneration ConversionFromKeyMemberType { get; }
   public ConversionOperatorsGeneration UnsafeConversionToKeyMemberType { get; }
   public ConversionOperatorsGeneration ConversionToKeyMemberType { get; }
   public StringComparison DefaultStringComparison { get; }
   public SerializationFrameworks SerializationFrameworks { get; }

   public AllValueObjectSettings(
      AttributeData valueObjectAttribute,
      bool hasStringKey)
   {
      KeyMemberAccessModifier = valueObjectAttribute.FindKeyMemberAccessModifier() ?? Constants.ValueObject.DEFAULT_KEY_MEMBER_ACCESS_MODIFIER;
      KeyMemberKind = valueObjectAttribute.FindKeyMemberKind() ?? Constants.ValueObject.DEFAULT_KEY_MEMBER_KIND;
      KeyMemberName = valueObjectAttribute.FindKeyMemberName() ?? KeyMemberAccessModifier.GetDefaultValueObjectKeyMemberName(KeyMemberKind);
      SkipKeyMember = valueObjectAttribute.FindSkipKeyMember() ?? false;
      SkipFactoryMethods = valueObjectAttribute.FindSkipFactoryMethods() ?? false;
      ConstructorAccessModifier = valueObjectAttribute.FindConstructorAccessModifier() ?? Constants.ValueObject.DEFAULT_CONSTRUCTOR_ACCESS_MODIFIER;
      CreateFactoryMethodName = valueObjectAttribute.FindCreateFactoryMethodName() ?? Constants.Methods.CREATE;
      TryCreateFactoryMethodName = valueObjectAttribute.FindTryCreateFactoryMethodName() ?? Constants.Methods.TRY_CREATE;
      EmptyStringInFactoryMethodsYieldsNull = hasStringKey && (valueObjectAttribute.FindEmptyStringInFactoryMethodsYieldsNull() ?? false);
      NullInFactoryMethodsYieldsNull = EmptyStringInFactoryMethodsYieldsNull || (valueObjectAttribute.FindNullInFactoryMethodsYieldsNull() ?? false);
      SkipIComparable = valueObjectAttribute.FindSkipIComparable() ?? false;
      SkipIParsable = SkipFactoryMethods || (valueObjectAttribute.FindSkipIParsable() ?? false);
      SkipISpanParsable = SkipFactoryMethods || (valueObjectAttribute.FindSkipISpanParsable() ?? false) || SkipIParsable; // ISpanParsable<T> inherits from IParsable<T>, so if IParsable is skipped, ISpanParsable must also be skipped
      SkipIFormattable = valueObjectAttribute.FindSkipIFormattable() ?? false;
      SkipEqualityComparison = valueObjectAttribute.FindSkipEqualityComparison() ?? false;
      SkipToString = valueObjectAttribute.FindSkipToString() ?? false;
      AdditionOperators = SkipFactoryMethods ? OperatorsGeneration.None : valueObjectAttribute.FindAdditionOperators();
      SubtractionOperators = SkipFactoryMethods ? OperatorsGeneration.None : valueObjectAttribute.FindSubtractionOperators();
      MultiplyOperators = SkipFactoryMethods ? OperatorsGeneration.None : valueObjectAttribute.FindMultiplyOperators();
      DivisionOperators = SkipFactoryMethods ? OperatorsGeneration.None : valueObjectAttribute.FindDivisionOperators();
      EqualityComparisonOperators = valueObjectAttribute.FindEqualityComparisonOperators();
      ComparisonOperators = valueObjectAttribute.FindComparisonOperators();
      DefaultInstancePropertyName = valueObjectAttribute.FindDefaultInstancePropertyName() ?? "Empty";
      AllowDefaultStructs = valueObjectAttribute.FindAllowDefaultStructs();
      ConversionToKeyMemberType = valueObjectAttribute.FindConversionToKeyMemberType() ?? ConversionOperatorsGeneration.Implicit;
      UnsafeConversionToKeyMemberType = valueObjectAttribute.FindUnsafeConversionToKeyMemberType() ?? ConversionOperatorsGeneration.Explicit;
      ConversionFromKeyMemberType = valueObjectAttribute.FindConversionFromKeyMemberType() ?? ConversionOperatorsGeneration.Explicit;
      DefaultStringComparison = valueObjectAttribute.FindDefaultStringComparison();
      SerializationFrameworks = valueObjectAttribute.FindSerializationFrameworks();

      // Comparison operators depend on the equality comparison operators
      if (SkipEqualityComparison || EqualityComparisonOperators == OperatorsGeneration.None)
      {
         ComparisonOperators = OperatorsGeneration.None;
         EqualityComparisonOperators = OperatorsGeneration.None;
      }
      else if (ComparisonOperators > EqualityComparisonOperators)
      {
         EqualityComparisonOperators = ComparisonOperators;
      }
   }

   public override bool Equals(object? obj)
   {
      return obj is AllValueObjectSettings other && Equals(other);
   }

   public bool Equals(AllValueObjectSettings? other)
   {
      if (ReferenceEquals(other, null))
         return false;
      if (ReferenceEquals(this, other))
         return true;

      return KeyMemberAccessModifier == other.KeyMemberAccessModifier
             && KeyMemberKind == other.KeyMemberKind
             && KeyMemberName == other.KeyMemberName
             && SkipKeyMember == other.SkipKeyMember
             && SkipFactoryMethods == other.SkipFactoryMethods
             && ConstructorAccessModifier == other.ConstructorAccessModifier
             && CreateFactoryMethodName == other.CreateFactoryMethodName
             && TryCreateFactoryMethodName == other.TryCreateFactoryMethodName
             && EmptyStringInFactoryMethodsYieldsNull == other.EmptyStringInFactoryMethodsYieldsNull
             && NullInFactoryMethodsYieldsNull == other.NullInFactoryMethodsYieldsNull
             && SkipIComparable == other.SkipIComparable
             && SkipIParsable == other.SkipIParsable
             && SkipISpanParsable == other.SkipISpanParsable
             && SkipIFormattable == other.SkipIFormattable
             && SkipEqualityComparison == other.SkipEqualityComparison
             && SkipToString == other.SkipToString
             && AdditionOperators == other.AdditionOperators
             && SubtractionOperators == other.SubtractionOperators
             && MultiplyOperators == other.MultiplyOperators
             && DivisionOperators == other.DivisionOperators
             && ComparisonOperators == other.ComparisonOperators
             && EqualityComparisonOperators == other.EqualityComparisonOperators
             && DefaultInstancePropertyName == other.DefaultInstancePropertyName
             && AllowDefaultStructs == other.AllowDefaultStructs
             && ConversionToKeyMemberType == other.ConversionToKeyMemberType
             && UnsafeConversionToKeyMemberType == other.UnsafeConversionToKeyMemberType
             && ConversionFromKeyMemberType == other.ConversionFromKeyMemberType
             && DefaultStringComparison == other.DefaultStringComparison
             && SerializationFrameworks == other.SerializationFrameworks;
   }

   public override int GetHashCode()
   {
      unchecked
      {
         var hashCode = (int)KeyMemberAccessModifier;
         hashCode = (hashCode * 397) ^ (int)KeyMemberKind;
         hashCode = (hashCode * 397) ^ KeyMemberName.GetHashCode();
         hashCode = (hashCode * 397) ^ SkipKeyMember.GetHashCode();
         hashCode = (hashCode * 397) ^ SkipFactoryMethods.GetHashCode();
         hashCode = (hashCode * 397) ^ (int)ConstructorAccessModifier;
         hashCode = (hashCode * 397) ^ CreateFactoryMethodName.GetHashCode();
         hashCode = (hashCode * 397) ^ TryCreateFactoryMethodName.GetHashCode();
         hashCode = (hashCode * 397) ^ EmptyStringInFactoryMethodsYieldsNull.GetHashCode();
         hashCode = (hashCode * 397) ^ NullInFactoryMethodsYieldsNull.GetHashCode();
         hashCode = (hashCode * 397) ^ SkipIComparable.GetHashCode();
         hashCode = (hashCode * 397) ^ SkipIParsable.GetHashCode();
         hashCode = (hashCode * 397) ^ SkipISpanParsable.GetHashCode();
         hashCode = (hashCode * 397) ^ SkipIFormattable.GetHashCode();
         hashCode = (hashCode * 397) ^ SkipEqualityComparison.GetHashCode();
         hashCode = (hashCode * 397) ^ SkipToString.GetHashCode();
         hashCode = (hashCode * 397) ^ (int)AdditionOperators;
         hashCode = (hashCode * 397) ^ (int)SubtractionOperators;
         hashCode = (hashCode * 397) ^ (int)MultiplyOperators;
         hashCode = (hashCode * 397) ^ (int)DivisionOperators;
         hashCode = (hashCode * 397) ^ (int)ComparisonOperators;
         hashCode = (hashCode * 397) ^ (int)EqualityComparisonOperators;
         hashCode = (hashCode * 397) ^ DefaultInstancePropertyName.GetHashCode();
         hashCode = (hashCode * 397) ^ AllowDefaultStructs.GetHashCode();
         hashCode = (hashCode * 397) ^ (int)ConversionToKeyMemberType;
         hashCode = (hashCode * 397) ^ (int)UnsafeConversionToKeyMemberType;
         hashCode = (hashCode * 397) ^ (int)ConversionFromKeyMemberType;
         hashCode = (hashCode * 397) ^ (int)DefaultStringComparison;
         hashCode = (hashCode * 397) ^ (int)SerializationFrameworks;

         return hashCode;
      }
   }
}
