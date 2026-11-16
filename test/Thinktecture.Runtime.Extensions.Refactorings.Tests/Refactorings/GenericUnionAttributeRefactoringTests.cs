using System.Reflection;
using System.Threading.Tasks;
using Thinktecture.Runtime.Tests.TestAdHocUnions;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.CodeRefactoringVerifier<Thinktecture.CodeAnalysis.Refactorings.SwitchMapCompletionRefactoringProvider>;

namespace Thinktecture.Runtime.Tests.Refactorings;

// The union type of this test carries the generic UnionAttribute.
public class GenericUnionAttributeRefactoringTests
{
   private static readonly Assembly[] _references = [typeof(ComplexValueObjectAttribute).Assembly, typeof(TestUnionWithGenericUnionAttribute).Assembly];

   [Fact]
   public async Task Should_generate_switch_arguments_when_union_has_generic_UnionAttribute()
   {
      var code = """

         using System;
         using Thinktecture;
         using Thinktecture.Runtime.Tests.TestAdHocUnions;

         namespace TestNamespace
         {
            public class Test
            {
               public void Do()
               {
                  var testUnion = (TestUnionWithGenericUnionAttribute)"hello";

                  testUnion.[||]{|CS1501:Switch|}();
               }
            }
         }
         """;

      var fixedCode = """

         using System;
         using Thinktecture;
         using Thinktecture.Runtime.Tests.TestAdHocUnions;

         namespace TestNamespace
         {
            public class Test
            {
               public void Do()
               {
                  var testUnion = (TestUnionWithGenericUnionAttribute)"hello";

                  testUnion.Switch(
                     text: static x => { },
                     int32: static x => { });
               }
            }
         }
         """;

      await Verifier.VerifyRefactoringAsync(code, fixedCode, _references, codeActionIndex: 0);
   }
}
