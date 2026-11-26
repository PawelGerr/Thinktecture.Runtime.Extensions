using System.Collections.Generic;

namespace Thinktecture.Runtime.Tests.TestAdHocUnions;

// ReSharper disable once InconsistentNaming
[AdHocUnion<List<TypeParamRef1>, TypeParamRef1[]>(SingleBackingFieldType = typeof(IEnumerable<TypeParamRef1>), SkipCSharpUnion = true)]
public partial class TestUnion_generic_with_TypeParamRef<T>
   where T : notnull;
