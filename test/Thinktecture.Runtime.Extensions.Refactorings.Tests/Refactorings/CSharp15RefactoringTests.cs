using System.Reflection;
using System.Threading.Tasks;
using Thinktecture.Runtime.Tests.TestAdHocUnions;
using Verifier = Thinktecture.Runtime.Tests.Verifiers.CodeRefactoringVerifier<Thinktecture.CodeAnalysis.Refactorings.SwitchMapCompletionRefactoringProvider>;

namespace Thinktecture.Runtime.Tests.Refactorings;

public class CSharp15RefactoringTests
{
   private static readonly Assembly[] _unionReferences = [typeof(ComplexValueObjectAttribute).Assembly, typeof(TestUnion_class_string_int).Assembly];

   [Fact]
   public async Task Should_generate_switch_arguments_when_source_contains_native_union_and_closed_type()
   {
      var code = """

         using System;
         using Thinktecture;
         using Thinktecture.Runtime.Tests.TestAdHocUnions;

         namespace TestNamespace
         {
            public sealed record Cat(string Name);
            public sealed record Dog(string Name);
            public union NativePet(Cat, Dog);
            public closed record Shape;

            public class Test
            {
               public void Do()
               {
                  var testUnion = (TestUnion_class_string_int)"hello";

                  testUnion.[||]{|CS1501:Switch|}();
               }
            }
         }
         """ + CSharp15Polyfills.Source;

      var fixedCode = """

         using System;
         using Thinktecture;
         using Thinktecture.Runtime.Tests.TestAdHocUnions;

         namespace TestNamespace
         {
            public sealed record Cat(string Name);
            public sealed record Dog(string Name);
            public union NativePet(Cat, Dog);
            public closed record Shape;

            public class Test
            {
               public void Do()
               {
                  var testUnion = (TestUnion_class_string_int)"hello";

                  testUnion.Switch(
                     @string: static x => { },
                     int32: static x => { });
               }
            }
         }
         """ + CSharp15Polyfills.Source;

      await Verifier.VerifyRefactoringAsync(code, fixedCode, _unionReferences, codeActionIndex: 0);
   }
}
