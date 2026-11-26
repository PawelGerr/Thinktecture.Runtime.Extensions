namespace Thinktecture.Runtime.Tests.TestTypes;

[AdHocUnion<int, string>(ValueMemberName = "RawValue", SkipCSharpUnion = true)]
public partial class RenamedValueUnion;
