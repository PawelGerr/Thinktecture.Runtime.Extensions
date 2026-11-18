using System;

namespace Thinktecture.Runtime.Tests.TestEnums;

// ReSharper disable once InconsistentNaming
[SmartEnum<int>]
[ObjectFactory<ReadOnlySpan<char>>]
public partial class SmartEnum_IntBased_WithReadOnlySpanOfCharObjectFactory
{
   public static readonly SmartEnum_IntBased_WithReadOnlySpanOfCharObjectFactory Item1 = new(1);
   public static readonly SmartEnum_IntBased_WithReadOnlySpanOfCharObjectFactory Item2 = new(2);

   public static ValidationError? Validate(ReadOnlySpan<char> value, IFormatProvider? provider, out SmartEnum_IntBased_WithReadOnlySpanOfCharObjectFactory? item)
   {
      var key = Int32.Parse(value, provider);
      return Validate(key, provider, out item);
   }
}
