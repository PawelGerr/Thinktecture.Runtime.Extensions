namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<int?, int>(
   SingleBackingFieldType = typeof(int?),
   T1IsStateless = true,
   SkipCSharpUnion = true)]
public partial class TestUnion_class_stateless_nullableint_int_SingleBackingFieldType_nullableint;
