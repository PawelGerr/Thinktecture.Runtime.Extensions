namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<FooStruct, FooStruct, Foo1>(
   SingleBackingFieldType = typeof(IFoo),
   T1IsStateless = true,
   T1Name = "None",
   T2Name = "Some",
   SkipCSharpUnion = true)]
public partial class TestUnion_class_stateless_and_stateful_FooStruct_Foo1_SingleBackingFieldType;
