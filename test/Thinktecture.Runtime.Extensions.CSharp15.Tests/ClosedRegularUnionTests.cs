using System;
using System.Linq;

namespace Thinktecture.Runtime.Tests;

[RegularUnion]
public closed partial record ClosedShape
{
   public sealed record Circle(double Radius) : ClosedShape;

   public sealed record Square(double Side) : ClosedShape;
}

// The modifier 'closed' is on the second declaration, which does not carry the attribute.
[RegularUnion]
public partial class ClosedAnimal
{
   public sealed class Dog : ClosedAnimal;

   public sealed class Cat : ClosedAnimal;
}

public closed partial class ClosedAnimal;

[RegularUnion]
[UnionSwitchMapOverload(StopAt = [typeof(Failure)])]
public closed partial class ClosedApiResponse
{
   public sealed class Success : ClosedApiResponse;

   [RegularUnion]
   public closed partial class Failure : ClosedApiResponse
   {
      public sealed class NotFound : Failure;

      public sealed class Unauthorized : Failure;
   }
}

// The nested union has no modifier. Its generated part declares it as 'closed'.
[RegularUnion]
public closed partial class ClosedApiResponseWithGeneratedClosedFailure
{
   public sealed class Success : ClosedApiResponseWithGeneratedClosedFailure;

   [RegularUnion]
   public partial class Failure : ClosedApiResponseWithGeneratedClosedFailure
   {
      public sealed class NotFound : Failure;

      public sealed class Unauthorized : Failure;
   }
}

[RegularUnion]
public closed partial record ClosedResult<T>
{
   public sealed record Success(T Value) : ClosedResult<T>;

   public sealed record Failure(string Error) : ClosedResult<T>;
}

// Every switch expression in this class has no discard arm. The project treats CS8509 as an error,
// so the build proves that the compiler accepts these switch expressions as exhaustive.
public class ClosedRegularUnionTests
{
   [Fact]
   public void Should_match_every_case_when_switching_over_closed_record_union()
   {
      Describe(new ClosedShape.Circle(1)).Should().Be("circle 1");
      Describe(new ClosedShape.Square(2)).Should().Be("square 2");

      static string Describe(ClosedShape shape)
      {
         return shape switch
         {
            ClosedShape.Circle circle => "circle " + circle.Radius,
            ClosedShape.Square square => "square " + square.Side
         };
      }
   }

   [Fact]
   public void Should_match_every_case_when_closed_modifier_is_on_other_partial_declaration()
   {
      Describe(new ClosedAnimal.Dog()).Should().Be("dog");
      Describe(new ClosedAnimal.Cat()).Should().Be("cat");

      static string Describe(ClosedAnimal animal)
      {
         return animal switch
         {
            ClosedAnimal.Dog => "dog",
            ClosedAnimal.Cat => "cat"
         };
      }
   }

   [Fact]
   public void Should_match_leaf_types_when_nested_union_is_closed()
   {
      Describe(new ClosedApiResponse.Success()).Should().Be("success");
      Describe(new ClosedApiResponse.Failure.NotFound()).Should().Be("not found");
      Describe(new ClosedApiResponse.Failure.Unauthorized()).Should().Be("unauthorized");

      static string Describe(ClosedApiResponse response)
      {
         return response switch
         {
            ClosedApiResponse.Success => "success",
            ClosedApiResponse.Failure.NotFound => "not found",
            ClosedApiResponse.Failure.Unauthorized => "unauthorized"
         };
      }
   }

   [Fact]
   public void Should_match_intermediate_type_when_nested_union_is_closed()
   {
      Describe(new ClosedApiResponse.Success()).Should().Be("success");
      Describe(new ClosedApiResponse.Failure.NotFound()).Should().Be("failure");

      static string Describe(ClosedApiResponse response)
      {
         return response switch
         {
            ClosedApiResponse.Success => "success",
            ClosedApiResponse.Failure => "failure"
         };
      }
   }

   [Fact]
   public void Should_match_every_case_when_switching_over_closed_nested_union()
   {
      Describe(new ClosedApiResponse.Failure.NotFound()).Should().Be("not found");
      Describe(new ClosedApiResponse.Failure.Unauthorized()).Should().Be("unauthorized");

      static string Describe(ClosedApiResponse.Failure failure)
      {
         return failure switch
         {
            ClosedApiResponse.Failure.NotFound => "not found",
            ClosedApiResponse.Failure.Unauthorized => "unauthorized"
         };
      }
   }

   [Fact]
   public void Should_match_intermediate_type_when_nested_union_has_no_modifier()
   {
      Describe(new ClosedApiResponseWithGeneratedClosedFailure.Success()).Should().Be("success");
      Describe(new ClosedApiResponseWithGeneratedClosedFailure.Failure.Unauthorized()).Should().Be("failure");

      static string Describe(ClosedApiResponseWithGeneratedClosedFailure response)
      {
         return response switch
         {
            ClosedApiResponseWithGeneratedClosedFailure.Success => "success",
            ClosedApiResponseWithGeneratedClosedFailure.Failure => "failure"
         };
      }
   }

   [Fact]
   public void Should_match_every_case_when_switching_over_generic_closed_union()
   {
      ClosedResult<int> success = new ClosedResult<int>.Success(42);

      var result = success switch
      {
         ClosedResult<int>.Success s => "success " + s.Value,
         ClosedResult<int>.Failure f => "failure " + f.Error
      };

      result.Should().Be("success 42");
      Describe(new ClosedResult<string>.Failure("error")).Should().Be("failure error");

      static string Describe<T>(ClosedResult<T> value)
      {
         return value switch
         {
            ClosedResult<T>.Success s => "success " + s.Value,
            ClosedResult<T>.Failure f => "failure " + f.Error
         };
      }
   }

   [Fact]
   public void Should_provide_generated_Switch_and_Map_when_union_is_closed()
   {
      ClosedShape shape = new ClosedShape.Circle(3);
      ClosedAnimal animal = new ClosedAnimal.Cat();
      ClosedApiResponse response = new ClosedApiResponse.Failure.NotFound();

      shape.Switch(circle: c => "circle " + c.Radius,
                   square: s => "square " + s.Side)
           .Should().Be("circle 3");

      animal.Map(dog: "dog",
                 cat: "cat")
            .Should().Be("cat");

      response.Switch(success: _ => "success",
                      failureNotFound: _ => "not found",
                      failureUnauthorized: _ => "unauthorized")
              .Should().Be("not found");

      response.Map(success: "success",
                   failure: "failure")
              .Should().Be("failure");
   }

   [Fact]
   public void Should_convert_from_constructor_argument_when_union_is_closed()
   {
      ClosedResult<int> result = 5;

      result.Should().Be(new ClosedResult<int>.Success(5));
      result.Switch(success: s => s.Value,
                    failure: _ => -1)
            .Should().Be(5);
   }

   [Theory]
   [InlineData(typeof(ClosedShape), true)]
   [InlineData(typeof(ClosedAnimal), true)]
   [InlineData(typeof(ClosedApiResponse), true)]
   [InlineData(typeof(ClosedApiResponse.Failure), true)]
   [InlineData(typeof(ClosedApiResponseWithGeneratedClosedFailure), true)]
   [InlineData(typeof(ClosedResult<>), true)]
   [InlineData(typeof(ClosedApiResponseWithGeneratedClosedFailure.Failure), true)]
   public void Should_keep_type_closed_when_generated_part_has_no_closed_modifier(Type type, bool expectedIsClosed)
   {
      var isClosed = type.GetCustomAttributesData()
                         .Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.IsClosedTypeAttribute");

      isClosed.Should().Be(expectedIsClosed);
      type.IsAbstract.Should().BeTrue();
   }
}
