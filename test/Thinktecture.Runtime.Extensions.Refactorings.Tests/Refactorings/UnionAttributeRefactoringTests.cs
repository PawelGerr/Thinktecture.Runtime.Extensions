using System.Reflection;
using System.Threading.Tasks;
using Thinktecture.Runtime.Tests.TestRegularUnions;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.CodeRefactoringVerifier<Thinktecture.CodeAnalysis.Refactorings.SwitchMapCompletionRefactoringProvider>;

namespace Thinktecture.Runtime.Tests.Refactorings;

// The union type of this test carries the non-generic UnionAttribute.
public class UnionAttributeRefactoringTests
{
   private static readonly Assembly[] _references = [typeof(ComplexValueObjectAttribute).Assembly, typeof(TestUnionWithUnionAttribute).Assembly];

   [Fact]
   public async Task Should_generate_switch_arguments_when_union_has_UnionAttribute()
   {
      var code = """

         using System;
         using Thinktecture;
         using Thinktecture.Runtime.Tests.TestRegularUnions;

         namespace TestNamespace
         {
            public class Test
            {
               public void Do()
               {
                  TestUnionWithUnionAttribute testUnion = new TestUnionWithUnionAttribute.First();

                  testUnion.[||]{|CS1501:Switch|}();
               }
            }
         }
         """;

      var fixedCode = """

         using System;
         using Thinktecture;
         using Thinktecture.Runtime.Tests.TestRegularUnions;

         namespace TestNamespace
         {
            public class Test
            {
               public void Do()
               {
                  TestUnionWithUnionAttribute testUnion = new TestUnionWithUnionAttribute.First();

                  testUnion.Switch(
                     first: static x => { },
                     second: static x => { });
               }
            }
         }
         """;

      await Verifier.VerifyRefactoringAsync(code, fixedCode, _references, codeActionIndex: 0);
   }
}
