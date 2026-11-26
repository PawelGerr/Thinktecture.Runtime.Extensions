using System.Collections.Generic;

// ReSharper disable once CheckNamespace
namespace Thinktecture;

/// <summary>
/// Configurations of an ad hoc union that do not fit a C# 15 union. The generator reports them as TTRESG086,
/// and the analyzer reports them as TTRESG085 when the user writes the attribute <c>System.Runtime.CompilerServices.UnionAttribute</c>.
/// Each declaration is a format string: <c>{0}</c> is the text between the ad hoc union attribute and the declaration,
/// and <c>{1}</c> is the type identifier. The obstacle is the name that the comments in <c>AdHocUnionSourceGenerator.FindCSharpUnionObstacles</c>
/// give to each check; <c>_OBSTACLE_TEXTS</c> in <c>CSharp15AdHocUnionSourceGeneratorTests</c> maps the name to a fixed part of its text.
/// The declarations use only types of the base class library.
/// </summary>
public static class CSharpUnionObstacleRows
{
   public static IReadOnlyList<(string Declaration, string Obstacle)> Rows { get; } =
   [
      ("[AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)] {0} public partial class {1};", "ConstructorAccessModifier"),
      ("[AdHocUnion<int, string>(ValueMemberName = \"Raw\")] {0} public partial class {1};", "ValueMemberName"),
      ("[AdHocUnion<int, string>(ValueMemberAccessModifier = AccessModifier.Internal)] {0} public partial class {1};", "ValueMemberAccessModifier"),
      ("[AdHocUnion<int, string>(SingleBackingFieldType = typeof(System.IComparable))] {0} public partial class {1};", "SingleBackingFieldType"),
      ("[AdHocUnion<string, string>(T1Name = \"Text\", T2Name = \"Other\")] {0} public partial class {1};", "DuplicateMemberType"),
      ("[AdHocUnion<int, System.Version>(T2IsStateless = true)] {0} public partial class {1};", "StatelessReferenceType")
   ];
}
