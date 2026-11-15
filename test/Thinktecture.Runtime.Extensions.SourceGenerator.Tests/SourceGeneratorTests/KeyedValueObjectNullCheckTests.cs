using System.Linq;
using Thinktecture.CodeAnalysis.ValueObjects;

namespace Thinktecture.Runtime.Tests.SourceGeneratorTests;

public class KeyedValueObjectNullCheckTests : SourceGeneratorTestsBase
{
   public KeyedValueObjectNullCheckTests(ITestOutputHelper output)
      : base(output, 100_000)
   {
   }

   [Fact]
   public void Should_test_HasValue_in_conversion_to_key_when_struct_has_unconstrained_generic_key()
   {
      var source = """

         using System;
         using Thinktecture;

         #nullable enable

         namespace Thinktecture.Tests
         {
            [ValueObject<TypeParamRef1>]
            public partial struct GenericKeyValueObject<T>
               where T : notnull
            {
            }
         }

         """;
      var outputs = GetGeneratedOutputs<ValueObjectSourceGenerator>(source,
                                                                    [typeof(ComplexValueObjectAttribute).Assembly],
                                                                    ["'T': an attribute type argument cannot use type parameters"]);

      outputs.Single(kvp => kvp.Key.EndsWith("Thinktecture.Tests.GenericKeyValueObject`1.ValueObject.g.cs")).Value.Should().Contain("return !obj.HasValue ? default(T) : obj.Value._value;");
   }
}
