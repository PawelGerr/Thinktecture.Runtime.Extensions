namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<TypeParamRef1, TypeParamRef1, Foo1>(
   SingleBackingFieldType = typeof(IFoo),
   T1IsStateless = true,
   T1Name = "None",
   T2Name = "Some",
   SkipCSharpUnion = true)]
public partial class TestUnion_generic_class_stateless_and_stateful_TypeParamRef1_Foo1_SingleBackingFieldType<T>
   where T : IFoo;
