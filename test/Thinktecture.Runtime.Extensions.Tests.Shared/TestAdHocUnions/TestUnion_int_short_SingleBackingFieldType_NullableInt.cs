namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<int, short>(SingleBackingFieldType = typeof(int?), SkipCSharpUnion = true)]
public partial class TestUnion_int_short_SingleBackingFieldType_NullableInt;
