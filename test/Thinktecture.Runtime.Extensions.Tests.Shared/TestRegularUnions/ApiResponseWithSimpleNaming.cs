namespace Thinktecture.Runtime.Tests.TestRegularUnions;

[RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
[UnionSwitchMapOverload(StopAt = [typeof(Failure)])]
public partial class ApiResponseWithSimpleNaming
{
   public sealed class Success : ApiResponseWithSimpleNaming;

   [RegularUnion]
   public abstract partial class Failure : ApiResponseWithSimpleNaming
   {
      private Failure()
      {
      }

      public sealed class NotFound : Failure;

      public sealed class Unauthorized : Failure;
   }
}
