namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<TypeParamRef1, int>(
   T1IsStateless = true,
   SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
   MapMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
   SkipCSharpUnion = true)]
public partial struct TestUnion_generic_struct_stateless_unconstrained_TypeParamRef1_int<T>;
