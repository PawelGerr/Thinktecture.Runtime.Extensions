using System.Collections.Generic;

namespace Thinktecture.Runtime.Tests.TestRegularUnions;

[RegularUnion]
public partial record TestUnionWithInterface
{
   public sealed record Child1(IReadOnlyList<string> List) : TestUnionWithInterface;
}
