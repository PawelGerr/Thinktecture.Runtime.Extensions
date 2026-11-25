namespace Thinktecture.Runtime.Tests.TestRegularUnions;

[RegularUnion]
[UnionSwitchMapOverload(StopAt = [typeof(Failure)])]
public partial class ApiResponse
{
   public sealed class Success : ApiResponse;

   [RegularUnion]
#pragma warning disable TTRESG111 // "abstract" on purpose: the tests need a union that the user declares "abstract", and this project must compile as C# 13.
   public abstract partial class Failure : ApiResponse
#pragma warning restore TTRESG111
   {
      private Failure()
      {
      }

      public sealed class NotFound : Failure;

      public sealed class Unauthorized : Failure;
   }
}
