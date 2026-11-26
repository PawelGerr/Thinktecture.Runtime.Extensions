namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<int, string>(ValueMemberAccessModifier = AccessModifier.Internal,
                         SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
                         MapMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads,
                         SkipCSharpUnion = true)]
public partial class TestUnion_class_int_string_ValueMemberAccessModifier_internal
{
   // Reads the now-internal Value from inside the type to prove in-type access still compiles.
   public object? ReadValueInternally() => Value;
}
