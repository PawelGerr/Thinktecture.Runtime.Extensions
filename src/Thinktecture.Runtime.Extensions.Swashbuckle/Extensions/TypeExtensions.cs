namespace Thinktecture;

internal static class TypeExtensions
{
   public static Type NormalizeStructType(this Type sourceType, Type targetType)
   {
      // Make Nullable<TargetType> if it is a struct and the sourceType is a nullable struct as well.
      if (!sourceType.IsValueType || !targetType.IsValueType)
         return targetType;

      if (ReferenceEquals(Nullable.GetUnderlyingType(sourceType), null) || !ReferenceEquals(Nullable.GetUnderlyingType(targetType), null))
         return targetType;

      return typeof(Nullable<>).MakeGenericType(targetType);
   }
}
