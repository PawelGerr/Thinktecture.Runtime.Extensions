namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// This type uses the generic UnionAttribute on purpose. It proves that the attribute generates code.
[Union<string, int>(T1Name = "Text",
                    SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads)]
public partial class TestUnionWithGenericUnionAttribute;
