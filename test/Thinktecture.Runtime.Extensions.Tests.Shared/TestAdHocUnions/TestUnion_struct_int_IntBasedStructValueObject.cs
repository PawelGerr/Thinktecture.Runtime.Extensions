using Thinktecture.Runtime.Tests.TestValueObjects;

namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<int, IntBasedStructValueObject>]
public partial struct TestUnion_struct_int_IntBasedStructValueObject;
