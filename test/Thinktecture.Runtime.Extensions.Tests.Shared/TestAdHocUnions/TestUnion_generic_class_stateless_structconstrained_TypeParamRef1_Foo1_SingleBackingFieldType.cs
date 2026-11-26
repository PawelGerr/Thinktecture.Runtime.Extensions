namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

public readonly struct FooStruct : IFoo
{
   public string Bar => "fooStruct";
}

// ReSharper disable once InconsistentNaming
[AdHocUnion<TypeParamRef1, Foo1>(
   SingleBackingFieldType = typeof(IFoo),
   T1IsStateless = true,
   T2IsNullableReferenceType = true,
   SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
   MapMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
   SkipCSharpUnion = true)]
public partial class TestUnion_generic_class_stateless_structconstrained_TypeParamRef1_Foo1_SingleBackingFieldType<T>
   where T : struct, IFoo;
