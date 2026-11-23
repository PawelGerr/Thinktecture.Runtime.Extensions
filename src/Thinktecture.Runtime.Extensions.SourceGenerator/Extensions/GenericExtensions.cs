namespace Thinktecture;

public static class GenericExtensions
{
   public static bool NullableEquals<T>(this T? obj, T? other)
      where T : class, IEquatable<T>
   {
      if (ReferenceEquals(obj, null))
         return ReferenceEquals(other, null);

      if (ReferenceEquals(other, null))
         return false;

      return obj.Equals(other);
   }
}
