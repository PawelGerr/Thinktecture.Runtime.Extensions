namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<TypeParamRef1, int>(
   T1IsStateless = true,
   UseSingleBackingField = true)]
public partial class TestUnion_generic_class_stateless_structconstrained_TypeParamRef1_int_UseSingleBackingField<T>
   where T : struct;
