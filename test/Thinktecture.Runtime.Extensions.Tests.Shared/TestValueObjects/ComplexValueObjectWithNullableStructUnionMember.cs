using Thinktecture.Runtime.Tests.TestAdHocUnions;

namespace Thinktecture.Runtime.Tests.TestValueObjects;

[ComplexValueObject]
public partial class ComplexValueObjectWithNullableStructUnionMember
{
   public TestUnion_struct_nullablestring_int_with_ObjectFactory? Member { get; }
   public int Other { get; }
}
