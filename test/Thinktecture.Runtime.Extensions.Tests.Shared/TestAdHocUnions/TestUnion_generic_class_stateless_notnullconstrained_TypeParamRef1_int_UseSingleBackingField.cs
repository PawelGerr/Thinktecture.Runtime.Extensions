namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<TypeParamRef1, int>(
   T1IsStateless = true,
   UseSingleBackingField = true,
   SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
   MapMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
   SkipCSharpUnion = true)]
public partial class TestUnion_generic_class_stateless_notnullconstrained_TypeParamRef1_int_UseSingleBackingField<T>
   where T : notnull;
