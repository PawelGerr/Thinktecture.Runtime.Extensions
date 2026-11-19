using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Thinktecture.CodeAnalysis.RegularUnions;
using VerifyXunit;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

public class RegularUnionSourceGeneratorTests : SourceGeneratorTestsBase
{
   public RegularUnionSourceGeneratorTests(ITestOutputHelper output)
      : base(output, 37_000)
   {
   }

   [Fact]
   public async Task Should_generate_record_with_generic()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record Result<T>
            {
               public partial record Success(T Value) : Result<T>;

               public partial record Failure(string Error) : Result<T>;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_conversion_for_non_unique_ctor_arguments()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record Result<T>
            {
               public partial record Success(T Value) : Result<T>;

               public partial record Failure(string Error) : Result<T>;

               public partial record Failure2(string Error) : Result<T>;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_conversion_for_non_unique_non_primary_ctor_arguments()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record Result<T>
            {
               public sealed record Success(T Value) : Result<T>
               {
                  public Success(string value) : this(default(T)!)
                  {
                  }
               }

               public sealed record Failure(string Error) : Result<T>;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_ignore_private_ctors_when_generating_implicit_conversions()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record Result<T>
            {
               public sealed record Success(T Value) : Result<T>
               {
                  private Success(string value) : this(default(T)!)
                  {
                  }
               }

               public sealed record Failure(string Error) : Result<T>;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_conversion_for_non_unique_generic_ctor_arguments()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record Result<T>
            {
               public partial record Success(T Value) : Result<T>;

               public partial record Success2(T Value) : Result<T>;

               public partial record Failure(string Error) : Result<T>;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_record_with_generic_without_implicit_conversion()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(ConversionFromValue = ConversionOperatorsGeneration.None)]
            public partial record Result<T>
            {
               public partial record Success(T Value) : Result<T>;

               public partial record Failure(string Error) : Result<T>;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_implicit_conversion_if_base_union_has_required_property()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record Result<T>
            {
               public required string Property { get; set; }

               public partial record Success(T Value) : Result<T>;

               public partial record Failure(string Error) : Result<T>;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_implicit_conversion_if_base_union_has_required_field()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record Result<T>
            {
               public required string Field;

               public partial record Success(T Value) : Result<T>;

               public partial record Failure(string Error) : Result<T>;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_implicit_conversion_if_derived_union_has_required_property()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record Result<T>
            {
               public partial record Success(T Value) : Result<T>
               {
                  public required string Property { get; set; }
               }

               public partial record Failure(string Error) : Result<T>;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_implicit_conversion_if_derived_has_required_field()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record Result<T>
            {
               public partial record Success(T Value) : Result<T>
               {
                  public required string Field;
               }

               public partial record Failure(string Error) : Result<T>;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_implicit_conversion_if_derived_has_an_interface()
   {
      var source = """
         using System;
         using System.Collections.Generic;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1(IReadOnlyList<string> List) : TestUnion;

               public sealed class Child2 : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_implicit_conversion_if_derived_accepts_base_class_as_ctor_arg_1()
   {
      var source = """
         using System;
         using System.Collections.Generic;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1(TestUnion Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_implicit_conversion_if_derived_accepts_base_class_as_ctor_arg_2()
   {
      var source = """
         using System;
         using System.Collections.Generic;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public class Child1 : TestUnion
               {
                  private Child1()
                  {
                  }

                  public sealed class Child2(TestUnion value) : Child1;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_implicit_conversion_if_derived_accepts_base_class_as_ctor_arg_3()
   {
      var source = """
         using System;
         using System.Collections.Generic;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public class Child1 : TestUnion
               {
                  private Child1()
                  {
                  }

                  public sealed class Child2(Child1 value) : Child1;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_implicit_conversion_if_derived_accepts_base_class_as_ctor_arg_4()
   {
      var source = """
         using System;
         using System.Collections.Generic;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public class BaseClass;

            [RegularUnion]
            public partial class TestUnion : BaseClass
            {
               public class Child1(BaseClass value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_record_with_multiple_implicit_conversions()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record Result<T>
            {
               public partial record Success(T Value) : Result<T>;

               public partial record Failure(string Error) : Result<T>
               {
                  public Failure(int error) : this(error.ToString())
                  {
                  }
               };
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_record_with_multiple_explicit_conversions_if_configured()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(ConversionFromValue = ConversionOperatorsGeneration.Explicit)]
            public partial record Result<T>
            {
               public partial record Success(T Value) : Result<T>;

               public partial record Failure(string Error) : Result<T>
               {
                  public Failure(int error) : this(error.ToString())
                  {
                  }
               };
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_record_with_and_without_generic()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record Result<T>
            {
               public partial record Success(T Value) : Result<T>;

               public partial record Failure(string Error) : Result<T>;
            }

            [RegularUnion]
            public partial record Result
            {
               public partial record Success : Result;

               public partial record Failure(string Error) : Result;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Result`1.RegularUnion.g.cs",
                        "Thinktecture.Tests.Result.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_record_with_non_default_ctor()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record TestUnion
            {
               public string Name { get; }

               private TestUnion(string name)
               {
                  Name = name;
               }

               public sealed record Child1(string Name) : TestUnion(Name);

               public sealed record Child2(string Name) : TestUnion(Name);
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_class_without_ctor()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion;

               public sealed class Child2 : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_class_with_classes_having_same_name()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion;

               public sealed class Child2 : TestUnion
               {
                  public sealed class Child1 : TestUnion;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_special_chars()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class _1TestUnionWithSpecialChars
            {
               public sealed class _1Test : _1TestUnionWithSpecialChars;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests._1TestUnionWithSpecialChars.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_use_custom_SwitchMapStateParameterName()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(SwitchMapStateParameterName = "context")]
            public partial class TestUnion
            {
               public sealed class Test : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public void Should_not_generate_union_without_derived_types()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      outputs.Should().BeEmpty();
   }

   [Fact]
   public async Task Should_handle_single_derived_type()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class OnlyChild : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_with_UnionSwitchMapOverload_attribute()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            [UnionSwitchMapOverload(StopAt = [typeof(Child1)])]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion;
               public sealed class Child2 : TestUnion;
               public sealed class Child3 : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_with_multiple_UnionSwitchMapOverload_attributes()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            [UnionSwitchMapOverload(StopAt = [typeof(Child1)])]
            [UnionSwitchMapOverload(StopAt = [typeof(Child1), typeof(Child2)])]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion;
               public sealed class Child2 : TestUnion;
               public sealed class Child3 : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_ignore_protected_constructors_when_generating_implicit_conversions()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion
               {
                  protected Child1(string value)
                  {
                  }

                  public Child1(int value)
                  {
                  }
               }

               public sealed class Child2 : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_ignore_internal_constructors_when_generating_implicit_conversions()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion
               {
                  internal Child1(string value)
                  {
                  }

                  public Child1(int value)
                  {
                  }
               }

               public sealed class Child2 : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_ignore_constructors_with_zero_parameters()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion
               {
                  public Child1()
                  {
                  }
               }

               public sealed class Child2(string Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_ignore_constructors_with_two_parameters()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion
               {
                  public Child1(string value1, string value2)
                  {
                  }
               }

               public sealed class Child2(int Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_ignore_constructors_with_multiple_parameters()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion
               {
                  public Child1(string a, int b, bool c)
                  {
                  }
               }

               public sealed class Child2(decimal Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_deep_inheritance_hierarchy_three_levels()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public class Level1 : TestUnion
               {
                  private Level1()
                  {
                  }

                  public class Level2 : Level1
                  {
                     private Level2()
                     {
                     }

                     public sealed class Level3(string Value) : Level2;
                  }
               }

               public sealed class Child2 : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_multiple_branches_of_inheritance()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public class Branch1 : TestUnion
               {
                  private Branch1()
                  {
                  }

                  public sealed class Branch1Child1(int Value) : Branch1;
                  public sealed class Branch1Child2(string Value) : Branch1;
               }

               public class Branch2 : TestUnion
               {
                  private Branch2()
                  {
                  }

                  public sealed class Branch2Child1(bool Value) : Branch2;
                  public sealed class Branch2Child2(decimal Value) : Branch2;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_abstract_derived_types()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public abstract class AbstractChild : TestUnion
               {
                  private AbstractChild()
                  {
                  }

                  public sealed class ConcreteGrandChild(string Value) : AbstractChild;
               }

               public sealed class Child2 : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_mixed_sealed_and_non_sealed_derived_types()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class SealedChild(string Value) : TestUnion;

               public class NonSealedChild : TestUnion
               {
                  private NonSealedChild()
                  {
                  }

                  public sealed class GrandChild(int Value) : NonSealedChild;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_constructor_with_optional_parameters()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion
               {
                  public Child1(string value = "default")
                  {
                  }
               }

               public sealed class Child2(int Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_ignore_constructor_with_ref_parameter()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion
               {
                  public Child1(ref string value)
                  {
                  }
               }

               public sealed class Child2(int Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_ignore_constructor_with_out_parameter()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion
               {
                  public Child1(out int value)
                  {
                     value = 0;
                  }
               }

               public sealed class Child2(string Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_ignore_constructor_with_in_parameter()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion
               {
                  public Child1(in int value)
                  {
                  }
               }

               public sealed class Child2(string Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_constructor_with_params_array()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion
               {
                  public Child1(params string[] values)
                  {
                  }
               }

               public sealed class Child2(int Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_switch_methods_when_disabled()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(SwitchMethods = SwitchMapMethodsGeneration.None)]
            public partial class TestUnion
            {
               public sealed class Child1(string Value) : TestUnion;
               public sealed class Child2(int Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_map_methods_when_disabled()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(MapMethods = SwitchMapMethodsGeneration.None)]
            public partial class TestUnion
            {
               public sealed class Child1(string Value) : TestUnion;
               public sealed class Child2(int Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_switch_and_map_methods_when_both_disabled()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(SwitchMethods = SwitchMapMethodsGeneration.None, MapMethods = SwitchMapMethodsGeneration.None)]
            public partial class TestUnion
            {
               public sealed class Child1(string Value) : TestUnion;
               public sealed class Child2(int Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_internal_derived_types()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               internal sealed class InternalChild(string Value) : TestUnion;
               public sealed class PublicChild(int Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_union_inheriting_from_base_class()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public class BaseClass
            {
               public string BaseProperty { get; set; } = "";
            }

            [RegularUnion]
            public partial class TestUnion : BaseClass
            {
               public sealed class Child1(string Value) : TestUnion;
               public sealed class Child2(int Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_multiple_constructor_overloads_with_mixed_accessibility()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1 : TestUnion
               {
                  public Child1(string value)
                  {
                  }

                  private Child1(int value)
                  {
                  }

                  protected Child1(bool value)
                  {
                  }

                  internal Child1(decimal value)
                  {
                  }
               }

               public sealed class Child2 : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_derived_types_with_different_constructor_signatures()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1(string Value) : TestUnion;
               public sealed class Child2(int Value) : TestUnion;
               public sealed class Child3(bool Value) : TestUnion;
               public sealed class Child4(decimal Value) : TestUnion;
               public sealed class Child5(Guid Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_constructor_with_nullable_reference_type_parameter()
   {
      var source = """
         using System;
         using Thinktecture;

         #nullable enable

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1(string? Value) : TestUnion;
               public sealed class Child2(int Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_constructor_with_nullable_value_type_parameter()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public sealed class Child1(int? Value) : TestUnion;
               public sealed class Child2(string Value) : TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_very_deep_inheritance_hierarchy_five_levels()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class TestUnion
            {
               public class L1 : TestUnion
               {
                  private L1() { }

                  public class L2 : L1
                  {
                     private L2() { }

                     public class L3 : L2
                     {
                        private L3() { }

                        public class L4 : L3
                        {
                           private L4() { }

                           public sealed class L5(string Value) : L4;
                        }
                     }
                  }
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_prefix_parameter_names_when_union_is_inside_regular_class()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            public partial class Container
            {
               [RegularUnion]
               public partial record Result
               {
                  public sealed record Success : Result;
                  public sealed record Failure(string Error) : Result;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Container.Result.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_use_default_parameter_names_for_two_level_nested_types()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class ApiResponse
            {
               public sealed class Success : ApiResponse;

               [RegularUnion]
               public abstract partial class Failure : ApiResponse
               {
                  private Failure() { }

                  public sealed class NotFound : Failure;
                  public sealed class Unauthorized : Failure;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.ApiResponse.RegularUnion.g.cs",
                        "Thinktecture.Tests.ApiResponse.Failure.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_use_simple_parameter_names_for_two_level_nested_types()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
            public partial class ApiResponse
            {
               public sealed class Success : ApiResponse;

               [RegularUnion]
               public abstract partial class Failure : ApiResponse
               {
                  private Failure() { }

                  public sealed class NotFound : Failure;
                  public sealed class Unauthorized : Failure;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.ApiResponse.RegularUnion.g.cs",
                        "Thinktecture.Tests.ApiResponse.Failure.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_use_default_parameter_names_for_three_level_nested_types()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class Response
            {
               public sealed class Success : Response;

               [RegularUnion]
               public abstract partial class ErrorCategory : Response
               {
                  private ErrorCategory() { }

                  [RegularUnion]
                  public abstract partial class ClientError : ErrorCategory
                  {
                     private ClientError() { }

                     public sealed class BadRequest : ClientError;
                     public sealed class NotFound : ClientError;
                  }

                  [RegularUnion]
                  public abstract partial class ServerError : ErrorCategory
                  {
                     private ServerError() { }

                     public sealed class InternalError : ServerError;
                     public sealed class ServiceUnavailable : ServerError;
                  }
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Response.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.ClientError.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.ServerError.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_use_simple_parameter_names_for_three_level_nested_types()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
            public partial class Response
            {
               public sealed class Success : Response;

               [RegularUnion]
               public abstract partial class ErrorCategory : Response
               {
                  private ErrorCategory() { }

                  [RegularUnion]
                  public abstract partial class ClientError : ErrorCategory
                  {
                     private ClientError() { }

                     public sealed class BadRequest : ClientError;
                     public sealed class NotFound : ClientError;
                  }

                  [RegularUnion]
                  public abstract partial class ServerError : ErrorCategory
                  {
                     private ServerError() { }

                     public sealed class InternalError : ServerError;
                     public sealed class ServiceUnavailable : ServerError;
                  }
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Response.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.ClientError.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.ServerError.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_use_default_parameter_names_for_four_level_nested_types()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class DeepNested
            {
               public class Level1 : DeepNested
               {
                  private Level1() { }

                  public class Level2 : Level1
                  {
                     private Level2() { }

                     public class Level3 : Level2
                     {
                        private Level3() { }

                        public sealed class Level4(string Value) : Level3;
                     }
                  }
               }

               public sealed class TopLevel : DeepNested;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.DeepNested.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_use_simple_parameter_names_for_four_level_nested_types()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
            public partial class DeepNested
            {
               public class Level1 : DeepNested
               {
                  private Level1() { }

                  public class Level2 : Level1
                  {
                     private Level2() { }

                     public class Level3 : Level2
                     {
                        private Level3() { }

                        public sealed class Level4(string Value) : Level3;
                     }
                  }
               }

               public sealed class TopLevel : DeepNested;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.DeepNested.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_use_default_parameter_names_with_UnionSwitchMapOverload()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            [UnionSwitchMapOverload(StopAt = [typeof(ErrorCategory)])]
            public partial class Response
            {
               public sealed class Success : Response;

               [RegularUnion]
               public abstract partial class ErrorCategory : Response
               {
                  private ErrorCategory() { }

                  [RegularUnion]
                  public abstract partial class ClientError : ErrorCategory
                  {
                     private ClientError() { }

                     public sealed class BadRequest : ClientError;
                     public sealed class NotFound : ClientError;
                  }

                  [RegularUnion]
                  public abstract partial class ServerError : ErrorCategory
                  {
                     private ServerError() { }

                     public sealed class InternalError : ServerError;
                     public sealed class ServiceUnavailable : ServerError;
                  }
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Response.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.ClientError.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.ServerError.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_use_simple_parameter_names_with_UnionSwitchMapOverload()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
            [UnionSwitchMapOverload(StopAt = [typeof(ErrorCategory)])]
            public partial class Response
            {
               public sealed class Success : Response;

               [RegularUnion]
               public abstract partial class ErrorCategory : Response
               {
                  private ErrorCategory() { }

                  [RegularUnion]
                  public abstract partial class ClientError : ErrorCategory
                  {
                     private ClientError() { }

                     public sealed class BadRequest : ClientError;
                     public sealed class NotFound : ClientError;
                  }

                  [RegularUnion]
                  public abstract partial class ServerError : ErrorCategory
                  {
                     private ServerError() { }

                     public sealed class InternalError : ServerError;
                     public sealed class ServiceUnavailable : ServerError;
                  }
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Response.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.ClientError.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.ServerError.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_use_simple_parameter_names_with_multiple_UnionSwitchMapOverload()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
            [UnionSwitchMapOverload(StopAt = [typeof(ErrorCategory)])]
            [UnionSwitchMapOverload(StopAt = [typeof(ErrorCategory.ClientError), typeof(ErrorCategory.ServerError)])]
            public partial class Response
            {
               public sealed class Success : Response;

               [RegularUnion]
               public abstract partial class ErrorCategory : Response
               {
                  private ErrorCategory() { }

                  [RegularUnion]
                  public abstract partial class ClientError : ErrorCategory
                  {
                     private ClientError() { }

                     public sealed class BadRequest : ClientError;
                     public sealed class NotFound : ClientError;
                  }

                  [RegularUnion]
                  public abstract partial class ServerError : ErrorCategory
                  {
                     private ServerError() { }

                     public sealed class InternalError : ServerError;
                     public sealed class ServiceUnavailable : ServerError;
                  }
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Response.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.ClientError.RegularUnion.g.cs",
                        "Thinktecture.Tests.Response.ErrorCategory.ServerError.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_mixed_nested_and_non_nested_with_default_names()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class MixedResponse
            {
               public sealed class Success(string Value) : MixedResponse;
               public sealed class Pending : MixedResponse;

               [RegularUnion]
               public abstract partial class Error : MixedResponse
               {
                  private Error() { }

                  public sealed class NotFound : Error;
                  public sealed class Timeout : Error;
               }

               public sealed class Cancelled : MixedResponse;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.MixedResponse.RegularUnion.g.cs",
                        "Thinktecture.Tests.MixedResponse.Error.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_mixed_nested_and_non_nested_with_simple_names()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
            public partial class MixedResponse
            {
               public sealed class Success(string Value) : MixedResponse;
               public sealed class Pending : MixedResponse;

               [RegularUnion]
               public abstract partial class Error : MixedResponse
               {
                  private Error() { }

                  public sealed class NotFound : Error;
                  public sealed class Timeout : Error;
               }

               public sealed class Cancelled : MixedResponse;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.MixedResponse.RegularUnion.g.cs",
                        "Thinktecture.Tests.MixedResponse.Error.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_types_with_special_characters_with_simple_names()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
            public partial class _TestUnion
            {
               public class _Category : _TestUnion
               {
                  private _Category() { }

                  public sealed class _1Type : _Category;
                  public sealed class _2Type : _Category;
               }

               public sealed class _Direct : _TestUnion;
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests._TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_generic_nested_types_with_default_names()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class Container<T>
            {
               public sealed class Value(T Data) : Container<T>;

               public class Wrapper : Container<T>
               {
                  private Wrapper() { }

                  public sealed class Inner(T Data) : Wrapper;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Container`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_generic_nested_types_with_simple_names()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
            public partial class Container<T>
            {
               public sealed class Value(T Data) : Container<T>;

               public class Wrapper : Container<T>
               {
                  private Wrapper() { }

                  public sealed class Inner(T Data) : Wrapper;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.Container`1.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_backward_compatibility_when_property_not_set()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class BackwardCompatTest
            {
               public sealed class Direct : BackwardCompatTest;

               public class Category : BackwardCompatTest
               {
                  private Category() { }

                  public sealed class Item1(string Value) : Category;
                  public sealed class Item2(int Value) : Category;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.BackwardCompatTest.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_handle_explicit_default_mode()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Default)]
            public partial class ExplicitDefaultTest
            {
               public sealed class Direct : ExplicitDefaultTest;

               public class Category : ExplicitDefaultTest
               {
                  private Category() { }

                  public sealed class Item1(string Value) : Category;
                  public sealed class Item2(int Value) : Category;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.ExplicitDefaultTest.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_not_generate_parameter_for_nested_union_without_modifier_in_switch_and_map()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial class ApiResponse
            {
               public sealed class Success : ApiResponse;

               [RegularUnion]
               public partial class Failure : ApiResponse
               {
                  public sealed class NotFound : Failure;
                  public sealed class Unauthorized : Failure;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      var root = outputs.Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.RegularUnion.g.cs")).Value;
      root.Should().NotContain("@failure)");
      root.Should().NotContain("case global::Thinktecture.Tests.ApiResponse.Failure value:");
      outputs.Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.Failure.RegularUnion.g.cs")).Value.Should().Contain("abstract partial class Failure :");

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.ApiResponse.RegularUnion.g.cs",
                        "Thinktecture.Tests.ApiResponse.Failure.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_stop_at_and_partial_overloads_when_nested_unions_have_no_modifier()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads, MapMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads)]
            [UnionSwitchMapOverload(StopAt = [typeof(Failure.ClientFailure)])]
            [UnionSwitchMapOverload(StopAt = [typeof(Failure)])]
            public partial class ApiResponse
            {
               public sealed class Success : ApiResponse;

               [RegularUnion]
               public partial class Failure : ApiResponse
               {
                  public sealed class ServerError : Failure;

                  [RegularUnion]
                  public partial class ClientFailure : Failure
                  {
                     public sealed class NotFound : ClientFailure;
                     public sealed class Unauthorized : ClientFailure;
                  }
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      var root = outputs.Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.RegularUnion.g.cs")).Value;
      var mapPartially = GetTextFromUpTo(root, "public TResult MapPartially<TResult>(", "default:");
      var notFoundCase = GetTextFromUpTo(mapPartially, "case global::Thinktecture.Tests.ApiResponse.Failure.ClientFailure.NotFound:", "case ");
      notFoundCase.IndexOf("@failureClientFailure.IsSet", StringComparison.Ordinal).Should().BeGreaterThan(0);
      notFoundCase.IndexOf("@failure.IsSet", StringComparison.Ordinal).Should().BeGreaterThan(notFoundCase.IndexOf("@failureClientFailure.IsSet", StringComparison.Ordinal));
      mapPartially.Should().NotContain("case global::Thinktecture.Tests.ApiResponse.Failure:");
      mapPartially.Should().NotContain("case global::Thinktecture.Tests.ApiResponse.Failure.ClientFailure:");

      // The root file has all Switch and Map overloads for three member lists and is larger than the size limit of this class.
      await Verifier.Verify(root).UseTextForParameters("file=Thinktecture.Tests.ApiResponse.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_one_map_overload_per_parameter_count_when_nested_union_has_one_case()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            [UnionSwitchMapOverload(StopAt = [typeof(Failure)])]
            public partial class ApiResponse
            {
               public sealed class Success : ApiResponse;

               [RegularUnion]
               public partial class Failure : ApiResponse
               {
                  public sealed class NotFound : Failure;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      var root = outputs.Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.RegularUnion.g.cs")).Value;
      Regex.Matches(root, "public TResult Map<TResult>\\(").Count.Should().Be(1);
      root.Should().Contain("TResult @failureNotFound");

      await VerifyAsync("file=Thinktecture.Tests.ApiResponse.RegularUnion.g.cs", root);
   }

   [Fact]
   public void Should_generate_one_map_overload_per_parameter_count_when_nested_union_is_abstract()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            [UnionSwitchMapOverload(StopAt = [typeof(Failure)])]
            public partial class ApiResponse
            {
               public sealed class Success : ApiResponse;

               [RegularUnion]
               public abstract partial class Failure : ApiResponse
               {
                  public sealed class NotFound : Failure;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      var root = outputs.Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.RegularUnion.g.cs")).Value;
      Regex.Matches(root, "public TResult Map<TResult>\\(").Count.Should().Be(1);
   }

   [Fact]
   public void Should_generate_fallback_parameter_only_when_nested_union_has_no_modifier()
   {
      const string sourceTemplate = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(MapMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads)]
            public partial class ApiResponse
            {
               public sealed class Success : ApiResponse;

               public sealed class Pending : ApiResponse;

               [RegularUnion]
               public {0}partial class Error : ApiResponse
               {
                  public sealed class Timeout : Error;
                  public sealed class NotFound : Error;
               }

               public sealed class Cancelled : ApiResponse;
            }
         }
         """;
      var withAbstract = GetGeneratedOutputs<RegularUnionSourceGenerator>(sourceTemplate.Replace("{0}", "abstract "), typeof(RegularUnionAttribute).Assembly)
                         .Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.RegularUnion.g.cs")).Value;
      var withoutModifier = GetGeneratedOutputs<RegularUnionSourceGenerator>(sourceTemplate.Replace("{0}", ""), typeof(RegularUnionAttribute).Assembly)
                            .Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.RegularUnion.g.cs")).Value;

      // '\b' excludes the parameters of the cases of 'Error', e.g. '@errorTimeout'.
      Regex.IsMatch(withAbstract, @"@error\b").Should().BeFalse();

      var parameters = GetTextFromUpTo(withoutModifier, "public TResult MapPartially<TResult>(", "where TResult");
      var pendingIndex = parameters.IndexOf("@pending", StringComparison.Ordinal);
      var errorIndex = Regex.Match(parameters, @"@error\b").Index;
      var cancelledIndex = parameters.IndexOf("@cancelled", StringComparison.Ordinal);
      pendingIndex.Should().BeGreaterThan(0);
      errorIndex.Should().BeGreaterThan(pendingIndex);
      cancelledIndex.Should().BeGreaterThan(errorIndex);

      GetTextFromUpTo(withoutModifier, "public TResult Map<TResult>(", "#pragma warning restore CS0108")
         .Should().Be(GetTextFromUpTo(withAbstract, "public TResult Map<TResult>(", "#pragma warning restore CS0108"));
   }

   [Fact]
   public void Should_generate_one_map_and_map_partially_overload_per_parameter_count_when_stop_at_lists_have_equal_count()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion(MapMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads)]
            [UnionSwitchMapOverload(StopAt = [typeof(A)])]
            [UnionSwitchMapOverload(StopAt = [typeof(B)])]
            public partial class Root
            {
               [RegularUnion]
               public partial class A : Root
               {
                  public sealed class A1 : A;
                  public sealed class A2 : A;
               }

               [RegularUnion]
               public partial class B : Root
               {
                  public sealed class B1 : B;
                  public sealed class B2 : B;
               }
            }
         }
         """;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      // Both 'StopAt' lists have 3 cases and 4 members. Only the first of them gets 'Map' and 'MapPartially'; the compile gate rejects CS0111.
      var root = outputs.Single(o => o.Key.Contains("Thinktecture.Tests.Root.RegularUnion.g.cs")).Value;
      Regex.Matches(root, "public TResult Map<TResult>\\(").Count.Should().Be(2);
      Regex.Matches(root, "public TResult MapPartially<TResult>\\(").Count.Should().Be(2);
   }

   private static string GetTextFromUpTo(string text, string start, string end)
   {
      var startIndex = text.IndexOf(start, StringComparison.Ordinal);
      startIndex.Should().BeGreaterThanOrEqualTo(0, $"the text should contain '{start}'");

      var endIndex = text.IndexOf(end, startIndex + start.Length, StringComparison.Ordinal);

      return endIndex < 0 ? text[startIndex..] : text[startIndex..endIndex];
   }
}
