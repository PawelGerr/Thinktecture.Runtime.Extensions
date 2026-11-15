using Thinktecture.Runtime.Tests.TestValueObjects;

namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[Union<int, IntBasedStructValueObject>]
public partial struct TestUnion_struct_int_IntBasedStructValueObject;
