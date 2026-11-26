namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<Foo1, Foo1, FooStruct>(
   SingleBackingFieldType = typeof(IFoo),
   T1Name = "First",
   T2Name = "Second",
   SkipCSharpUnion = true)]
public partial class TestUnion_class_Foo1_Foo1_FooStruct_SingleBackingFieldType;
