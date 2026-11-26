namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<TypeParamRef1, string>(
   UseSingleBackingField = true,
   T1IsStateless = true,
   SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
   MapMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
   SkipCSharpUnion = true)]
public partial class TestUnion_generic_class_stateless_classconstrained_TypeParamRef1_string_UseSingleBackingField<T>
   where T : class;
