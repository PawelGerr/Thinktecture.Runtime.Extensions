namespace Thinktecture.Runtime.Tests.TestRegularUnions;

// This type uses the non-generic UnionAttribute on purpose. It proves that the attribute generates code.
[Union(SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads)]
public partial class TestUnionWithUnionAttribute
{
   public sealed class First : TestUnionWithUnionAttribute;

   public sealed class Second : TestUnionWithUnionAttribute
   {
      public string Value { get; }

      public Second(string value)
      {
         Value = value;
      }
   }
}
