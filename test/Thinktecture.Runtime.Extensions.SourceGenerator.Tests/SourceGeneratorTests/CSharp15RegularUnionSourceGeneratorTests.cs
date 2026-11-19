using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Thinktecture.CodeAnalysis.RegularUnions;
using VerifyXunit;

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

   // The nested union is declared without 'abstract' and without 'closed'. Its own generated part makes it closed.
   [Fact]
   public async Task Should_generate_closed_for_nested_union_when_root_is_declared_closed()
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
      outputs.Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.Failure.RegularUnion.g.cs")).Value.Should().Contain("closed partial class Failure :");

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
   public void Should_regenerate_with_generated_closed_when_closed_modifier_is_removed()
   {
      var outputs = GetGeneratedOutputsAfterEdit<RegularUnionSourceGenerator>(
         _SOURCE_WITH_CLOSED,
         _SOURCE_WITHOUT_CLOSED,
         ".RegularUnion",
         typeof(RegularUnionAttribute).Assembly);

      outputs.Should().ContainSingle().Which.Value.Should().Contain("closed partial class TestUnion :");
   }

   [Fact]
   public async Task Should_generate_closed_when_record_union_has_no_modifier()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record TestUnion
            {
               public sealed record Child1(string Name) : TestUnion;
               public sealed record Child2(int Number) : TestUnion;
            }
         }
         """ + CSharp15Polyfills.Source;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      outputs.Should().ContainSingle().Which.Value.Should().Contain("closed partial record TestUnion :");

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.TestUnion.RegularUnion.g.cs");
   }

   [Fact]
   public void Should_generate_closed_when_generic_record_union_has_no_modifier()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public partial record TestUnion<T>
            {
               public sealed record Success(T Value) : TestUnion<T>;
               public sealed record Failure(string Error) : TestUnion<T>;
            }
         }
         """ + CSharp15Polyfills.Source;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      outputs.Should().ContainSingle().Which.Value.Should().Contain("closed partial record TestUnion<T> :");
   }

   [Fact]
   public void Should_generate_no_modifier_when_union_is_declared_abstract()
   {
      var source = """
         using System;
         using Thinktecture;

         namespace Thinktecture.Tests
         {
            [RegularUnion]
            public abstract partial class TestUnion
            {
               public sealed class Child1 : TestUnion;
               public sealed class Child2 : TestUnion;
            }
         }
         """ + CSharp15Polyfills.Source;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      var output = outputs.Should().ContainSingle().Which.Value;
      output.Should().Contain("\npartial class TestUnion :");
      output.Should().NotContain("closed partial");
      output.Should().NotContain("abstract partial");
   }

   [Fact]
   public void Should_generate_abstract_when_language_version_is_csharp_14()
   {
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(_SOURCE_WITHOUT_MODIFIER + CSharp15Polyfills.Source, LanguageVersion.CSharp14, typeof(RegularUnionAttribute).Assembly);

      outputs.Should().ContainSingle().Which.Value.Should().Contain("abstract partial class TestUnion :");
   }

   [Fact]
   public void Should_generate_abstract_when_IsClosedTypeAttribute_is_missing()
   {
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(_SOURCE_WITHOUT_MODIFIER, typeof(RegularUnionAttribute).Assembly);

      outputs.Should().ContainSingle().Which.Value.Should().Contain("abstract partial class TestUnion :");
   }

   [Fact]
   public void Should_regenerate_with_closed_when_IsClosedTypeAttribute_is_added()
   {
      var outputs = GetGeneratedOutputsAfterEdit<RegularUnionSourceGenerator>(
         _SOURCE_WITHOUT_MODIFIER,
         _SOURCE_WITHOUT_MODIFIER + CSharp15Polyfills.Source,
         ".RegularUnion",
         typeof(RegularUnionAttribute).Assembly);

      outputs.Should().ContainSingle().Which.Value.Should().Contain("closed partial class TestUnion :");
   }

   [Fact]
   public void Should_regenerate_with_abstract_when_IsClosedTypeAttribute_is_removed()
   {
      var outputs = GetGeneratedOutputsAfterEdit<RegularUnionSourceGenerator>(
         _SOURCE_WITHOUT_MODIFIER + CSharp15Polyfills.Source,
         _SOURCE_WITHOUT_MODIFIER,
         ".RegularUnion",
         typeof(RegularUnionAttribute).Assembly);

      outputs.Should().ContainSingle().Which.Value.Should().Contain("abstract partial class TestUnion :");
   }

   [Fact]
   public async Task Should_generate_closed_for_root_and_nested_union_when_both_have_no_modifier()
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
         """ + CSharp15Polyfills.Source;
      var outputs = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly);

      outputs.Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.RegularUnion.g.cs")).Value.Should().Contain("closed partial class ApiResponse :");
      outputs.Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.Failure.RegularUnion.g.cs")).Value.Should().Contain("closed partial class Failure :");

      await VerifyAsync(outputs,
                        "Thinktecture.Tests.ApiResponse.RegularUnion.g.cs",
                        "Thinktecture.Tests.ApiResponse.Failure.RegularUnion.g.cs");
   }

   [Fact]
   public async Task Should_generate_same_members_for_csharp_14_and_csharp_15_when_nested_unions_have_no_modifier()
   {
      const string source = """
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
      var closedRoot = GetGeneratedOutputs<RegularUnionSourceGenerator>(source + CSharp15Polyfills.Source, typeof(RegularUnionAttribute).Assembly)
                       .Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.RegularUnion.g.cs")).Value;
      var abstractRoot = GetGeneratedOutputs<RegularUnionSourceGenerator>(source, typeof(RegularUnionAttribute).Assembly)
                         .Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.RegularUnion.g.cs")).Value;
      var csharp14Root = GetGeneratedOutputs<RegularUnionSourceGenerator>(source + CSharp15Polyfills.Source, LanguageVersion.CSharp14, typeof(RegularUnionAttribute).Assembly)
                         .Single(o => o.Key.Contains("Thinktecture.Tests.ApiResponse.RegularUnion.g.cs")).Value;

      closedRoot.Should().Contain("closed partial class ApiResponse :");
      closedRoot.Replace("closed partial", "abstract partial").Should().Be(abstractRoot);
      csharp14Root.Should().Be(abstractRoot);

      // The root file has all Switch and Map overloads for three member lists and is larger than the size limit of this class.
      await Verifier.Verify(closedRoot).UseTextForParameters("file=Thinktecture.Tests.ApiResponse.RegularUnion.g.cs");
   }

   private const string _SOURCE_WITHOUT_MODIFIER = """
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
