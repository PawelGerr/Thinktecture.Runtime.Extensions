namespace Thinktecture.Runtime.Tests.TestRegularUnions;

[RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
[UnionSwitchMapOverload(StopAt = [typeof(Failure)])]
public partial class ApiResponseWithSimpleNaming
{
   public sealed class Success : ApiResponseWithSimpleNaming;

   [RegularUnion]
#pragma warning disable TTRESG111 // "abstract" on purpose: the tests need a union that the user declares "abstract", and this project must compile as C# 13.
   public abstract partial class Failure : ApiResponseWithSimpleNaming
#pragma warning restore TTRESG111
   {
      private Failure()
      {
      }

      public sealed class NotFound : Failure;

      public sealed class Unauthorized : Failure;
   }
}
