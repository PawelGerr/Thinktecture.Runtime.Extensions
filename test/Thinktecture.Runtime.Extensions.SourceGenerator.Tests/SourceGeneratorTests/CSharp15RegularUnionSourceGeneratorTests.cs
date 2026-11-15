using System.Linq;
using System.Threading.Tasks;
using Thinktecture.CodeAnalysis.RegularUnions;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

public class CSharp15RegularUnionSourceGeneratorTests : SourceGeneratorTestsBase
{
   public CSharp15RegularUnionSourceGeneratorTests(ITestOutputHelper output)
      : base(output, 37_000)
   {
   }

   [Fact]
   public async Task Should_generate_closed_record()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public closed partial record TestUnion
            {
               public sealed record Child1(string Name) : TestUnion;
               public sealed record Child2(int Number) : TestUnion;
            }
         }
         """ + CSharp15Polyfills.Source;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_closed_class_with_closed_nested_union()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            [UnionSwitchMapOverload(StopAt = [typeof(Failure)])]
            public closed partial class ApiResponse
            {
               public sealed class Success : ApiResponse;

               [RegularUnion]
               public closed partial class Failure : ApiResponse
               {
                  public sealed class NotFound : Failure;
                  public sealed class Unauthorized : Failure;
               }
            }
         }
         """ + CSharp15Polyfills.Source;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.ApiResponse.RegularUnion.g.cs",
                        "Thinktecture.Tests.ApiResponse.Failure.RegularUnion.g.cs");
   }

   // The nested union is declared without 'abstract' and without 'closed'. Its own generated part makes it abstract,
   // but the generator of the root does not see that part and treats 'Failure' as a concrete case.
   // The snapshot of the root shows this behavior as it is: Switch/Map have a handler for 'Failure' and for its cases.
   [Fact]
   public async Task Should_generate_closed_class_with_nested_union_that_is_not_closed()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public closed partial class ApiResponse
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
         """ + CSharp15Polyfills.Source;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      outputs.Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.RegularUnion.g.cs")).Value.Should().NotContain("abstract partial");
      outputs.Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.Failure.RegularUnion.g.cs")).Value.Should().Contain("abstract partial class Failure");

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.ApiResponse.RegularUnion.g.cs",
                        "Thinktecture.Tests.ApiResponse.Failure.RegularUnion.g.cs");
   }

   [Fact]
   public void Should_not_emit_abstract_when_closed_modifier_is_on_other_partial_declaration()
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

            public closed partial class TestUnion;
         }
         """ + CSharp15Polyfills.Source;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      var output = outputs.Should().ContainSingle().Which.Value;
      output.Should().Contain("partial class TestUnion :");
      output.Should().NotContain("abstract partial");
   }

   [Fact]
   public void Should_not_emit_abstract_when_closed_union_has_object_factory()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            [ObjectFactory<string>]
            public closed partial class TestUnion
            {
               public static ValidationError? Validate(string? value, IFormatProvider? provider, out TestUnion? item)
               {
                  item = value == "1" ? new Child1() : new Child2();
                  return null;
               }

               public sealed class Child1 : TestUnion;
               public sealed class Child2 : TestUnion;
            }
         }
         """ + CSharp15Polyfills.Source;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      var output = outputs.Should().ContainSingle().Which.Value;
      output.Should().Contain("partial class TestUnion :");
      output.Should().NotContain("abstract partial");
   }

   [Fact]
   public void Should_regenerate_without_abstract_when_closed_modifier_is_added()
   {
      var outputs = GetGeneratedOutputsAfterEdit<RegularUnionSourceGenerator>(
         _SOURCE_WITHOUT_CLOSED,
         _SOURCE_WITH_CLOSED,
         ".RegularUnion",
         typeof(RegularUnionAttribute).Assembly);

      var output = outputs.Should().ContainSingle().Which.Value;
      output.Should().Contain("partial class TestUnion :");
      output.Should().NotContain("abstract partial");
   }

   [Fact]
   public void Should_regenerate_with_abstract_when_closed_modifier_is_removed()
   {
      var outputs = GetGeneratedOutputsAfterEdit<RegularUnionSourceGenerator>(
         _SOURCE_WITH_CLOSED,
         _SOURCE_WITHOUT_CLOSED,
         ".RegularUnion",
         typeof(RegularUnionAttribute).Assembly);

      outputs.Should().ContainSingle().Which.Value.Should().Contain("abstract partial class TestUnion :");
   }

   // The edit changes only the second partial declaration, which does not carry the attribute.
   private const string _SOURCE_WITHOUT_CLOSED = """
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

         public partial class TestUnion;
      }
      """ + CSharp15Polyfills.Source;

   private const string _SOURCE_WITH_CLOSED = """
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

         public closed partial class TestUnion;
      }
      """ + CSharp15Polyfills.Source;
}
