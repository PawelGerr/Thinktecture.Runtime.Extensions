namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<TypeParamRef1, Foo1>(
   SingleBackingFieldType = typeof(IFoo),
   T1IsStateless = true,
   SkipCSharpUnion = true)]
public partial class TestUnion_generic_class_stateless_structconstrained_TypeParamRef1_nonnullable_Foo1_SingleBackingFieldType<T>
   where T : struct, IFoo;
