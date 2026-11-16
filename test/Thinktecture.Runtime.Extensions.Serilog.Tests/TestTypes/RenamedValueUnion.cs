namespace Thinktecture.Runtime.Tests.TestTypes;

[AdHocUnion<int, string>(ValueMemberName = "RawValue")]
public partial class RenamedValueUnion;
