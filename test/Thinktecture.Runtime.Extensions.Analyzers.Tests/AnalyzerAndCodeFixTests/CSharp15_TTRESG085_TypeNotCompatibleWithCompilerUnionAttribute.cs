using System;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.AnalyzerVerifier<Thinktecture.CodeAnalysis.Diagnostics.ThinktectureRuntimeExtensionsAnalyzer>;

namespace Thinktecture.Runtime.Tests.AnalyzerAndCodeFixTests;

// An analyzer test does not run the source generator. A type with 'System.Runtime.CompilerServices.UnionAttribute' therefore has
// neither the generated constructors (compiler error CS9385) nor the generated property 'Value' (compiler error CS9386).
// Each test lists these compiler errors explicitly. A test source must not use generated members.
// ReSharper disable once InconsistentNaming
public class CSharp15_TTRESG085_TypeNotCompatibleWithCompilerUnionAttribute
{
   private const string _DIAGNOSTIC_ID = "TTRESG085";
   private const string _NEEDS_VALUE_PROPERTY = "a C# union needs a public property 'Value' of type 'object'";

   private const string _HEADER = """

      #nullable enable
      using System;
      using Thinktecture;

      namespace TestNamespace
      {
         public interface IPet;
         public sealed record Cat(string Name) : IPet;
         public sealed record Dog(string Name) : IPet;
         public sealed class None;
         public readonly struct Nothing;

      """;

   private const string _FOOTER = """

      }
      """ + CSharp15Polyfills.Source;

   private static Task VerifyAsync(string declaration, params DiagnosticResult[] expected)
   {
      return Verifier.VerifyAnalyzerAsync(_HEADER + declaration + _FOOTER, [typeof(AdHocUnionAttribute<,>).Assembly], expected);
   }

   private static DiagnosticResult Expect(string type, string reason, string fix)
   {
      return Verifier.Diagnostic(_DIAGNOSTIC_ID).WithLocation(0).WithArguments(type, reason, fix);
   }

   private static DiagnosticResult Constructors(string type, string accessModifier)
   {
      return Expect(type, $"'ConstructorAccessModifier' is '{accessModifier}', and a C# union needs public constructors", "Use public constructors or remove the attribute");
   }

   private static DiagnosticResult ValueName(string type, string name)
   {
      return Expect(type, $"'ValueMemberName' is '{name}', and {_NEEDS_VALUE_PROPERTY}", "Keep the name 'Value' or remove the attribute");
   }

   private static DiagnosticResult ValueAccess(string type, string accessModifier)
   {
      return Expect(type, $"'ValueMemberAccessModifier' is '{accessModifier}', and {_NEEDS_VALUE_PROPERTY}", "Make the property public or remove the attribute");
   }

   private static DiagnosticResult BackingFieldType(string type, string backingFieldType)
   {
      return Expect(type, $"'SingleBackingFieldType' is '{backingFieldType}', and {_NEEDS_VALUE_PROPERTY}", "Remove 'SingleBackingFieldType' or remove the attribute");
   }

   private static DiagnosticResult Duplicate(string type, string memberType)
   {
      return Expect(type, $"the member type '{memberType}' occurs more than once, and a duplicated member type has no public constructor, so it is not a case type of the C# union", "Use distinct member types or remove the attribute");
   }

   private static DiagnosticResult Stateless(string type, int memberIndex, string memberType)
   {
      return Expect(type, $"'T{memberIndex}IsStateless' is 'true' for the reference type '{memberType}', so its value is always 'null' and the type pattern '{memberType}' never matches", "Use a struct as the stateless member type or remove the attribute");
   }

   private static DiagnosticResult NotAnAdHocUnion(string type)
   {
      return Expect(type, "the attribute is supported only on an ad-hoc union", "Remove the attribute");
   }

   // CS9385: A union type must have at least one union creation member.
   private static DiagnosticResult NoConstructors()
   {
      return DiagnosticResult.CompilerError("CS9385").WithLocation(1);
   }

   // CS9386: A union member provider type must have an instance 'Value' property of type 'object?' or 'object'.
   private static DiagnosticResult NoValueProperty()
   {
      return DiagnosticResult.CompilerError("CS9386").WithLocation(1);
   }

   [Fact]
   public async Task Should_trigger_when_constructors_are_private()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        Constructors("TestUnion", "Private"));
   }

   [Fact]
   public async Task Should_trigger_when_constructors_are_internal()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Internal)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial class {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        Constructors("TestUnion", "Internal"));
   }

   [Fact]
   public async Task Should_trigger_when_value_property_is_renamed()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ValueMemberName = "Raw")]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        ValueName("TestUnion", "Raw"));
   }

   [Fact]
   public async Task Should_trigger_when_value_property_is_not_public()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ValueMemberAccessModifier = AccessModifier.Internal)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        ValueAccess("TestUnion", "Internal"));
   }

   [Fact]
   public async Task Should_trigger_when_single_backing_field_type_is_set()
   {
      await VerifyAsync("""
                           [AdHocUnion<Cat, Dog>(SingleBackingFieldType = typeof(IPet))]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial class {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        BackingFieldType("TestUnion", "IPet"));
   }

   [Fact]
   public async Task Should_trigger_when_member_type_is_duplicated()
   {
      await VerifyAsync("""
                           [AdHocUnion<string, string, int>(T1Name = "Text", T2Name = "Other")]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial class {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        Duplicate("TestUnion", "string"));
   }

   [Fact]
   public async Task Should_trigger_once_per_duplicated_member_type_when_ad_hoc_union_attribute_is_used()
   {
      await VerifyAsync("""
                           [AdHocUnion(typeof(string), typeof(int), typeof(string), typeof(int), typeof(string), T1Name = "A", T2Name = "B", T3Name = "C", T4Name = "D", T5Name = "E")]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        Duplicate("TestUnion", "string"),
                        Duplicate("TestUnion", "int"));
   }

   [Fact]
   public async Task Should_trigger_when_stateless_member_of_class_union_is_reference_type()
   {
      await VerifyAsync("""
                           [AdHocUnion<None, string>(T1IsStateless = true)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial class {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        Stateless("TestUnion", 1, "None"));
   }

   [Fact]
   public async Task Should_trigger_when_stateless_member_of_struct_union_is_reference_type()
   {
      await VerifyAsync("""
                           [AdHocUnion<string, None>(T2IsStateless = true)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        Stateless("TestUnion", 2, "None"));
   }

   [Fact]
   public async Task Should_trigger_for_each_member_when_two_stateless_members_are_reference_types()
   {
      await VerifyAsync("""
                           [AdHocUnion<None, Cat, int>(T1IsStateless = true, T2IsStateless = true)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        Stateless("TestUnion", 1, "None"),
                        Stateless("TestUnion", 2, "Cat"));
   }

   [Fact]
   public async Task Should_trigger_for_each_reason_when_value_property_is_not_public_and_has_backing_field_type()
   {
      await VerifyAsync("""
                           [AdHocUnion<Cat, Dog>(ValueMemberAccessModifier = AccessModifier.Private, SingleBackingFieldType = typeof(IPet))]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial class {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        ValueAccess("TestUnion", "Private"),
                        BackingFieldType("TestUnion", "IPet"));
   }

   [Fact]
   public async Task Should_trigger_only_for_name_when_renamed_value_property_is_not_public()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ValueMemberName = "Raw", ValueMemberAccessModifier = AccessModifier.Internal)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        ValueName("TestUnion", "Raw"));
   }

   [Fact]
   public async Task Should_trigger_for_each_reason_when_constructors_are_private_and_stateless_member_is_reference_type()
   {
      await VerifyAsync("""
                           [AdHocUnion<None, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private, T1IsStateless = true)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial class {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        Constructors("TestUnion", "Private"),
                        Stateless("TestUnion", 1, "None"));
   }

   [Fact]
   public async Task Should_trigger_at_attribute_when_attribute_is_on_another_partial_declaration()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)]
                           public partial struct {|#1:TestUnion|};

                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct TestUnion;
                        """,
                        NoConstructors(), NoValueProperty(),
                        Constructors("TestUnion", "Private"));
   }

   [Fact]
   public async Task Should_trigger_when_nested_IUnionMembers_is_internal()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct {|#1:TestUnion|} : TestUnion.IUnionMembers
                           {
                              internal interface IUnionMembers
                              {
                                 public static TestUnion Create(int value) => default;
                                 public static TestUnion Create(string value) => default;
                                 public object? Value { get; }
                              }

                              object? IUnionMembers.Value => null;
                           }
                        """,
                        NoConstructors(), NoValueProperty(),
                        Constructors("TestUnion", "Private"));
   }

   [Fact]
   public async Task Should_trigger_when_nested_IUnionMembers_is_a_class()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct {|#1:TestUnion|}
                           {
                              public sealed class IUnionMembers
                              {
                                 public static TestUnion Create(int value) => default;
                                 public static TestUnion Create(string value) => default;
                              }
                           }
                        """,
                        NoConstructors(), NoValueProperty(),
                        Constructors("TestUnion", "Private"));
   }

   [Fact]
   public async Task Should_trigger_when_nested_IUnionMembers_is_not_implemented()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct {|#1:TestUnion|}
                           {
                              public interface IUnionMembers
                              {
                                 public static TestUnion Create(int value) => default;
                                 public static TestUnion Create(string value) => default;
                                 public object? Value { get; }
                              }
                           }
                        """,
                        NoConstructors(), NoValueProperty(),
                        Constructors("TestUnion", "Private"));
   }

   [Fact]
   public async Task Should_trigger_only_for_stateless_member_when_union_has_union_member_provider()
   {
      await VerifyAsync("""
                           [AdHocUnion<None, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private, ValueMemberAccessModifier = AccessModifier.Internal, T1IsStateless = true)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct TestUnion : TestUnion.IUnionMembers
                           {
                              public interface IUnionMembers
                              {
                                 public static TestUnion Create(None value) => default;
                                 public static TestUnion Create(string value) => default;
                                 public object? Value { get; }
                              }

                              object? IUnionMembers.Value => null;
                           }
                        """,
                        Stateless("TestUnion", 1, "None"));
   }

   [Fact]
   public async Task Should_trigger_when_attribute_is_on_regular_union()
   {
      await VerifyAsync("""
                           [RegularUnion]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial class {|#1:TestUnion|}
                           {
                              public sealed class First : TestUnion;
                              public sealed class Second : TestUnion;
                           }
                        """,
                        NoConstructors(), NoValueProperty(),
                        NotAnAdHocUnion("TestUnion"));
   }

   [Fact]
   public async Task Should_trigger_when_attribute_is_on_keyed_value_object_with_public_constructor_and_object_key()
   {
      // With the source generator this type is a valid C# union, because it has a public constructor with one parameter and a public property 'Value'.
      await VerifyAsync("""
                           [ValueObject<object>(ConstructorAccessModifier = AccessModifier.Public, KeyMemberName = "Value", KeyMemberAccessModifier = AccessModifier.Public, KeyMemberKind = MemberKind.Property)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial class {|#1:TestValueObject|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        NotAnAdHocUnion("TestValueObject"));
   }

   [Fact]
   public async Task Should_trigger_when_attribute_is_on_complex_value_object()
   {
      await VerifyAsync("""
                           [ComplexValueObject(ConstructorAccessModifier = AccessModifier.Public)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial class {|#1:TestValueObject|}
                           {
                              public object? Value { get; }
                           }
                        """,
                        NoConstructors(),
                        NotAnAdHocUnion("TestValueObject"));
   }

   [Fact]
   public async Task Should_trigger_when_attribute_is_on_smart_enum()
   {
      await VerifyAsync("""
                           [SmartEnum<int>]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial class {|#1:TestEnum|}
                           {
                              public static readonly TestEnum Item = default!;
                           }
                        """,
                        NoConstructors(), NoValueProperty(),
                        NotAnAdHocUnion("TestEnum"));
   }

   [Fact]
   public async Task Should_not_trigger_when_struct_union_has_default_settings()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>]
                           [System.Runtime.CompilerServices.Union]
                           public partial struct {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty());
   }

   [Fact]
   public async Task Should_not_trigger_when_class_union_has_default_settings()
   {
      await VerifyAsync("""
                           [AdHocUnion(typeof(Cat), typeof(Dog))]
                           [System.Runtime.CompilerServices.Union]
                           public partial class {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty());
   }

   [Fact]
   public async Task Should_not_trigger_when_settings_do_not_affect_constructors_and_value_property()
   {
      await VerifyAsync("""
                           [AdHocUnion<Nothing, string>(T1IsStateless = true)]
                           [System.Runtime.CompilerServices.Union]
                           public partial struct {|#1:WithStatelessStruct|};

                           [AdHocUnion<Cat, Dog>(T1IsNullableReferenceType = true)]
                           [System.Runtime.CompilerServices.Union]
                           public partial class {|#2:WithNullableMember|};

                           [AdHocUnion<int, string>(UseSingleBackingField = true)]
                           [System.Runtime.CompilerServices.Union]
                           public partial struct {|#3:WithSingleBackingField|};

                           [AdHocUnion<Cat, Dog>(SingleBackingFieldType = typeof(object))]
                           [System.Runtime.CompilerServices.Union]
                           public partial class {|#4:WithObjectBackingField|};

                           [AdHocUnion<int, string>(FactoryMethodGeneration = FactoryMethodGeneration.Always, ConversionFromValue = ConversionOperatorsGeneration.None)]
                           [System.Runtime.CompilerServices.Union]
                           public partial struct {|#5:WithFactoryMethods|};

                           [AdHocUnion<int, string>(ValueMemberName = "Value", ValueMemberAccessModifier = AccessModifier.Public, ConstructorAccessModifier = UnionConstructorAccessModifier.Public)]
                           [System.Runtime.CompilerServices.Union]
                           public partial struct {|#6:WithExplicitDefaults|};

                           [AdHocUnion<int, string>]
                           [System.Runtime.CompilerServices.Union]
                           public ref partial struct {|#7:RefStructUnion|};
                        """,
                        DiagnosticResult.CompilerError("CS9385").WithLocation(1), DiagnosticResult.CompilerError("CS9386").WithLocation(1),
                        DiagnosticResult.CompilerError("CS9385").WithLocation(2), DiagnosticResult.CompilerError("CS9386").WithLocation(2),
                        DiagnosticResult.CompilerError("CS9385").WithLocation(3), DiagnosticResult.CompilerError("CS9386").WithLocation(3),
                        DiagnosticResult.CompilerError("CS9385").WithLocation(4), DiagnosticResult.CompilerError("CS9386").WithLocation(4),
                        DiagnosticResult.CompilerError("CS9385").WithLocation(5), DiagnosticResult.CompilerError("CS9386").WithLocation(5),
                        DiagnosticResult.CompilerError("CS9385").WithLocation(6), DiagnosticResult.CompilerError("CS9386").WithLocation(6),
                        DiagnosticResult.CompilerError("CS9385").WithLocation(7), DiagnosticResult.CompilerError("CS9386").WithLocation(7));
   }

   [Fact]
   public async Task Should_not_trigger_when_stateless_member_contains_type_parameter()
   {
      // Deliberate limit: a member type that contains TypeParamRef1 to TypeParamRef5 is not resolved.
      await VerifyAsync("""
                           [AdHocUnion<TypeParamRef1, string>(T1IsStateless = true)]
                           [System.Runtime.CompilerServices.Union]
                           public partial class {|#1:TestUnion|}<T>
                              where T : class;
                        """,
                        NoConstructors(), NoValueProperty());
   }

   [Fact]
   public async Task Should_not_trigger_when_union_has_no_attribute_of_dotnet()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private, ValueMemberName = "Raw")]
                           public partial struct First;

                           [AdHocUnion<Cat, Dog>(ValueMemberAccessModifier = AccessModifier.Internal, SingleBackingFieldType = typeof(IPet))]
                           public partial class Second;

                           [AdHocUnion<string, string, None>(T1Name = "Text", T2Name = "Other", T3IsStateless = true)]
                           public partial class Third;

                           [RegularUnion]
                           public partial class Fourth
                           {
                              public sealed class Case : Fourth;
                           }
                        """);
   }

   [Fact]
   public async Task Should_not_trigger_when_renamed_value_property_has_user_declared_Value()
   {
      // The compiler checks the user-declared property 'Value' (CS9386 for a wrong one).
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ValueMemberName = "Raw", ValueMemberAccessModifier = AccessModifier.Internal)]
                           [System.Runtime.CompilerServices.Union]
                           public partial struct {|#1:TestUnion|}
                           {
                              public object? Value => null;
                           }
                        """,
                        NoConstructors());
   }

   [Fact]
   public async Task Should_not_trigger_when_union_has_union_member_provider()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private, ValueMemberAccessModifier = AccessModifier.Internal)]
                           [System.Runtime.CompilerServices.Union]
                           public partial struct TestUnion : TestUnion.IUnionMembers
                           {
                              public interface IUnionMembers
                              {
                                 public static TestUnion Create(int value) => default;
                                 public static TestUnion Create(string value) => default;
                                 public object? Value { get; }
                              }

                              object? IUnionMembers.Value => null;
                           }
                        """);
   }

   [Fact]
   public async Task Should_not_trigger_when_generic_union_has_union_member_provider()
   {
      await VerifyAsync("""
                           [AdHocUnion<TypeParamRef1, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private, ValueMemberAccessModifier = AccessModifier.Internal)]
                           [System.Runtime.CompilerServices.Union]
                           public partial struct TestUnion<T> : TestUnion<T>.IUnionMembers
                           {
                              public interface IUnionMembers
                              {
                                 public static TestUnion<T> Create(T value) => default;
                                 public static TestUnion<T> Create(string value) => default;
                                 public object? Value { get; }
                              }

                              object? IUnionMembers.Value => null;
                           }
                        """);
   }

   [Fact]
   public async Task Should_not_trigger_when_base_class_implements_union_member_provider()
   {
      // The compiler accepts a union member provider that the union inherits from its base class.
      await VerifyAsync("""
                           public abstract class Base : TestUnion.IUnionMembers
                           {
                              object? TestUnion.IUnionMembers.Value => null;
                           }

                           [AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)]
                           [System.Runtime.CompilerServices.Union]
                           public partial class TestUnion : Base
                           {
                              public interface IUnionMembers
                              {
                                 public static TestUnion Create(int value) => null!;
                                 public static TestUnion Create(string value) => null!;
                                 public object? Value { get; }
                              }
                           }
                        """);
   }

   [Fact]
   public async Task Should_not_trigger_when_hand_written_union_has_only_object_factory()
   {
      // The members of this C# union are written by the user. Only the object factory comes from the library.
      await VerifyAsync("""
                           [ObjectFactory<string>]
                           [System.Runtime.CompilerServices.Union]
                           public partial class TestUnion
                           {
                              public TestUnion(int value) { Value = value; }
                              public TestUnion(string value) { Value = value; }
                              public object? Value { get; }

                              public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestUnion? item)
                              {
                                 item = ReferenceEquals(value, null) ? null : new TestUnion(value);
                                 return null;
                              }
                           }
                        """);
   }

   [Fact]
   public async Task Should_trigger_when_SkipCSharpUnion_is_true()
   {
      await VerifyAsync("""
                           [AdHocUnion<int, string>(SkipCSharpUnion = true)]
                           [{|#0:System.Runtime.CompilerServices.Union|}]
                           public partial struct {|#1:TestUnion|};
                        """,
                        NoConstructors(), NoValueProperty(),
                        Expect("TestUnion", "'SkipCSharpUnion' is 'true'", "Remove the attribute or remove 'SkipCSharpUnion'"));
   }

   public static TheoryData<string, string> SharedObstacleRows()
   {
      var data = new TheoryData<string, string>();

      foreach (var (declaration, obstacle) in CSharpUnionObstacleRows.Rows)
      {
         data.Add(declaration, obstacle);
      }

      return data;
   }

   // The rows are shared with the tests of TTRESG086 of the generator, so that both diagnostics cover the same configurations.
   // Each row expects the reason of its own obstacle, so a row that triggers TTRESG085 for another reason fails.
   [Theory]
   [MemberData(nameof(SharedObstacleRows))]
   public async Task Should_trigger_for_each_shared_row(string declaration, string obstacle)
   {
      var expected = obstacle switch
      {
         "ConstructorAccessModifier" => Constructors("TestUnion", "Private"),
         "ValueMemberName" => ValueName("TestUnion", "Raw"),
         "ValueMemberAccessModifier" => ValueAccess("TestUnion", "Internal"),
         "SingleBackingFieldType" => BackingFieldType("TestUnion", "IComparable"),
         "DuplicateMemberType" => Duplicate("TestUnion", "string"),
         "StatelessReferenceType" => Stateless("TestUnion", 2, "Version"),
         _ => throw new ArgumentOutOfRangeException(nameof(obstacle), obstacle, "Unknown obstacle name.")
      };

      await VerifyAsync(String.Format(declaration, "[{|#0:System.Runtime.CompilerServices.Union|}]", "{|#1:TestUnion|}"),
                        NoConstructors(), NoValueProperty(),
                        expected);
   }

   // The generator adds the attribute to the generated part, together with the generated members.
   // The second source simulates the generated part. Its file name does not end with '.g.cs', because Roslyn drops a diagnostic
   // that an analyzer reports in a generated file, and the test would then pass also with a rule that reports the attribute.
   // The first two rows have no rule of TTRESG085 (ConversionFromValue is an obstacle of the generator only), so nothing is reported.
   // The last row is the control: with private constructors the analyzer reports TTRESG085 at the attribute in the second source.
   // The columns are: the ad hoc union attribute, whether TTRESG085 is expected.
   [Theory]
   [InlineData("[AdHocUnion<int, string>]", false)]
   [InlineData("[AdHocUnion<int, string>(ConversionFromValue = ConversionOperatorsGeneration.None)]", false)]
   [InlineData("[AdHocUnion<int, string>(ConstructorAccessModifier = UnionConstructorAccessModifier.Private)]", true)]
   public async Task Should_report_only_TTRESG085_rules_when_union_attribute_is_in_simulated_generated_part(string attribute, bool expectDiagnostic)
   {
      const string generatedPartFileName = "TestNamespace.TestUnion.AdHocUnion.cs";
      const string generatedPartSource = """
         #nullable enable
         namespace TestNamespace
         {
            [{0}]
            partial struct TestUnion
            {
               private readonly object? _value;

               public TestUnion(int value) { _value = value; }
               public TestUnion(string value) { _value = value; }

               public object? Value => _value;

               public bool HasValue => !global::System.Object.ReferenceEquals(_value, null);

               public bool TryGetValue(out int value)
               {
                  if (_value is int intValue)
                  {
                     value = intValue;
                     return true;
                  }

                  value = default;
                  return false;
               }

               public bool TryGetValue([global::System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out string value)
               {
                  value = _value as string;
                  return !global::System.Object.ReferenceEquals(value, null);
               }
            }
         }
         """;

      const string unionAttribute = "global::System.Runtime.CompilerServices.UnionAttribute";

      // The markup is added only when a diagnostic refers to it.
      var generatedPart = generatedPartSource.Replace("{0}", expectDiagnostic ? "{|#0:" + unionAttribute + "|}" : unionAttribute);
      DiagnosticResult[] expected = expectDiagnostic ? [Constructors("TestUnion", "Private")] : [];

      await Verifier.VerifyAnalyzerAsync(_HEADER + attribute + " public partial struct TestUnion;" + _FOOTER,
                                         [(generatedPartFileName, generatedPart)],
                                         [typeof(AdHocUnionAttribute<,>).Assembly],
                                         expected);
   }
}
