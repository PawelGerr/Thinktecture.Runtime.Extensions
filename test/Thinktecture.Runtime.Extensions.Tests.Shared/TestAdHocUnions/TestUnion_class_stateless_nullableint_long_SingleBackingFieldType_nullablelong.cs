namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<int?, long>(
   SingleBackingFieldType = typeof(long?),
   T1IsStateless = true,
   SkipCSharpUnion = true)]
public partial class TestUnion_class_stateless_nullableint_long_SingleBackingFieldType_nullablelong;
