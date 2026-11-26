using System;
using System.Globalization;

namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// A struct union whose string member can hold null. As a Nullable<T> member of a complex value object,
// the union has a value that is not null while its content is null.
// ReSharper disable once InconsistentNaming
[AdHocUnion<string, int>(T1IsNullableReferenceType = true)]
[ObjectFactory<string>(UseForSerialization = SerializationFrameworks.SystemTextJson | SerializationFrameworks.NewtonsoftJson)]
public partial struct TestUnion_struct_nullablestring_int_with_ObjectFactory
{
   public string ToValue()
   {
      return Switch(@string: text => Object.ReferenceEquals(text, null) ? "null" : "S:" + text,
                    int32: number => "N:" + number.ToString(CultureInfo.InvariantCulture));
   }

   public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestUnion_struct_nullablestring_int_with_ObjectFactory item)
   {
      // A failed validation must not return a default struct union, so the item is a placeholder in that case.
      item = new TestUnion_struct_nullablestring_int_with_ObjectFactory(0);

      if (Object.ReferenceEquals(value, null))
         return new ValidationError("The value must not be null.");

      if (value == "null")
      {
         item = new TestUnion_struct_nullablestring_int_with_ObjectFactory((string?)null);
         return null;
      }

      if (value.StartsWith("S:", StringComparison.Ordinal))
      {
         item = new TestUnion_struct_nullablestring_int_with_ObjectFactory(value.Substring(2));
         return null;
      }

      if (value.StartsWith("N:", StringComparison.Ordinal)
          && Int32.TryParse(value.Substring(2), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
      {
         item = new TestUnion_struct_nullablestring_int_with_ObjectFactory(number);
         return null;
      }

      return new ValidationError("The value has an invalid format.");
   }
}
