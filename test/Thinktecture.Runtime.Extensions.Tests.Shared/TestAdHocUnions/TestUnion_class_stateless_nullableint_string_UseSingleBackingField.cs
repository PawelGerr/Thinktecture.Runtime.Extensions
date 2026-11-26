namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<int?, string>(
   T1IsStateless = true,
   UseSingleBackingField = true,
   SkipCSharpUnion = true)]
public partial class TestUnion_class_stateless_nullableint_string_UseSingleBackingField;
