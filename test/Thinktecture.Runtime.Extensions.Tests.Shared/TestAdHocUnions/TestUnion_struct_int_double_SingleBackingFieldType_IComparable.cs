using System;

namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<int, double>(SingleBackingFieldType = typeof(IComparable), SkipCSharpUnion = true)]
public partial class TestUnion_struct_int_double_SingleBackingFieldType_IComparable;
