using System;
using System.Collections.Generic;
using System.Linq;
#if NET11_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif

namespace Thinktecture.Runtime.Tests;

// The unions in this file have neither 'closed' nor 'abstract' unless stated.
// The source generator declares them as 'closed', because the project compiles as C# 15.

[RegularUnion]
public partial record AutoClosedShape
{
   public sealed record Circle(double Radius) : AutoClosedShape;

   public sealed record Square(double Side) : AutoClosedShape;
}

[RegularUnion]
public partial record AutoClosedResult<T>
{
   public sealed record Success(T Value) : AutoClosedResult<T>;

   public sealed record Failure(string Error) : AutoClosedResult<T>;
}

// The declaration has an abstract member and no modifier.
[RegularUnion]
public partial record AutoClosedOrderState
{
   public abstract bool CanCancel { get; }

   public sealed record Pending : AutoClosedOrderState
   {
      public override bool CanCancel => true;
   }

   public sealed record Shipped : AutoClosedOrderState
   {
      public override bool CanCancel => false;
   }
}

// Opt-out: the union stays as in version 10.
#pragma warning disable TTRESG111
[RegularUnion]
public abstract partial record NotClosedShape
{
   public sealed record Circle : NotClosedShape;

   public sealed record Square : NotClosedShape;
}
#pragma warning restore TTRESG111

[RegularUnion(SwitchMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads, MapMethods = SwitchMapMethodsGeneration.DefaultWithPartialOverloads)]
public partial class AutoClosedApiResponse
{
   public sealed class Success : AutoClosedApiResponse;

   [RegularUnion]
   public partial class Failure : AutoClosedApiResponse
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

// Same hierarchy with StopAt overloads and without partial overloads.
[RegularUnion]
[UnionSwitchMapOverload(StopAt = [typeof(Failure.ClientFailure)])]
[UnionSwitchMapOverload(StopAt = [typeof(Failure)])]
public partial class AutoClosedApiResponseWithStopAt
{
   public sealed class Success : AutoClosedApiResponseWithStopAt;

   [RegularUnion]
   public partial class Failure : AutoClosedApiResponseWithStopAt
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

#if NET11_0_OR_GREATER
[RegularUnion]
[ObjectFactory<string>(UseForSerialization = SerializationFrameworks.SystemTextJson)]
public partial record AutoClosedWithFactory
{
   public sealed record A(int Value) : AutoClosedWithFactory;

   public sealed record B(int Value) : AutoClosedWithFactory;

   public static ValidationError? Validate(string? value, IFormatProvider? provider, out AutoClosedWithFactory? item)
   {
      item = ReferenceEquals(value, null) ? null : value.StartsWith('A') ? new A(int.Parse(value[1..])) : new B(int.Parse(value[1..]));
      return null;
   }

   public string ToValue() => Switch(a: a => "A" + a.Value, b: b => "B" + b.Value);
}

[RegularUnion]
[ObjectFactory<string>(UseForSerialization = SerializationFrameworks.SystemTextJson)]
[JsonPolymorphic(InferClosedTypePolymorphism = false)]
public partial record AutoClosedWithFactoryAndAttribute
{
   public sealed record A(int Value) : AutoClosedWithFactoryAndAttribute;

   public sealed record B(int Value) : AutoClosedWithFactoryAndAttribute;

   public static ValidationError? Validate(string? value, IFormatProvider? provider, out AutoClosedWithFactoryAndAttribute? item)
   {
      item = ReferenceEquals(value, null) ? null : value.StartsWith('A') ? new A(int.Parse(value[1..])) : new B(int.Parse(value[1..]));
      return null;
   }

   public string ToValue() => Switch(a: a => "A" + a.Value, b: b => "B" + b.Value);
}
#endif

// Every switch expression in this class has no discard arm. The project treats CS8509 as an error,
// so the build proves that the compiler treats the generated types as closed.
public class GeneratedClosedRegularUnionTests
{
   [Fact]
   public void Should_match_every_case_in_switch_expression_without_discard_when_union_has_no_modifier()
   {
      Describe(new AutoClosedShape.Circle(1)).Should().Be("circle 1");
      Describe(new AutoClosedShape.Square(2)).Should().Be("square 2");

      static string Describe(AutoClosedShape shape)
      {
         return shape switch
         {
            AutoClosedShape.Circle circle => "circle " + circle.Radius,
            AutoClosedShape.Square square => "square " + square.Side
         };
      }
   }

   [Fact]
   public void Should_match_every_leaf_in_switch_expression_without_discard_when_nested_unions_have_no_modifier()
   {
      DescribeLeaf(new AutoClosedApiResponse.Success()).Should().Be("success");
      DescribeLeaf(new AutoClosedApiResponse.Failure.ServerError()).Should().Be("server error");
      DescribeLeaf(new AutoClosedApiResponse.Failure.ClientFailure.NotFound()).Should().Be("not found");
      DescribeLeaf(new AutoClosedApiResponse.Failure.ClientFailure.Unauthorized()).Should().Be("unauthorized");

      DescribeGroup(new AutoClosedApiResponse.Success()).Should().Be("success");
      DescribeGroup(new AutoClosedApiResponse.Failure.ServerError()).Should().Be("failure");
      DescribeGroup(new AutoClosedApiResponse.Failure.ClientFailure.NotFound()).Should().Be("failure");
      DescribeGroup(new AutoClosedApiResponse.Failure.ClientFailure.Unauthorized()).Should().Be("failure");

      static string DescribeLeaf(AutoClosedApiResponse response)
      {
         return response switch
         {
            AutoClosedApiResponse.Success => "success",
            AutoClosedApiResponse.Failure.ServerError => "server error",
            AutoClosedApiResponse.Failure.ClientFailure.NotFound => "not found",
            AutoClosedApiResponse.Failure.ClientFailure.Unauthorized => "unauthorized"
         };
      }

      static string DescribeGroup(AutoClosedApiResponse response)
      {
         return response switch
         {
            AutoClosedApiResponse.Success => "success",
            AutoClosedApiResponse.Failure => "failure"
         };
      }
   }

   [Fact]
   public void Should_match_every_case_in_generic_method_when_generic_union_has_no_modifier()
   {
      Describe(new AutoClosedResult<int>.Success(1)).Should().Be("s");
      Describe(new AutoClosedResult<string>.Failure("error")).Should().Be("f");

      AutoClosedResult<int> r = 5;

      r.Should().Be(new AutoClosedResult<int>.Success(5));
      Describe(r).Should().Be("s");

      static string Describe<T>(AutoClosedResult<T> r) => r switch
      {
         AutoClosedResult<T>.Success => "s",
         AutoClosedResult<T>.Failure => "f"
      };
   }

   [Fact]
   public void Should_support_abstract_member_when_union_has_no_modifier()
   {
      AutoClosedOrderState pending = new AutoClosedOrderState.Pending();
      AutoClosedOrderState shipped = new AutoClosedOrderState.Shipped();

      pending.CanCancel.Should().BeTrue();
      shipped.CanCancel.Should().BeFalse();

      Describe(pending).Should().Be("pending");
      Describe(shipped).Should().Be("shipped");

      static string Describe(AutoClosedOrderState state)
      {
         return state switch
         {
            AutoClosedOrderState.Pending => "pending",
            AutoClosedOrderState.Shipped => "shipped"
         };
      }
   }

   [Fact]
   public void Should_call_leaf_handlers_when_switch_and_map_are_called_on_union_with_nested_unions()
   {
      Map(new AutoClosedApiResponse.Success()).Should().Be("success");
      Map(new AutoClosedApiResponse.Failure.ServerError()).Should().Be("se");
      Map(new AutoClosedApiResponse.Failure.ClientFailure.NotFound()).Should().Be("nf");
      Map(new AutoClosedApiResponse.Failure.ClientFailure.Unauthorized()).Should().Be("ua");

      Switch(new AutoClosedApiResponse.Success()).Should().Be("success");
      Switch(new AutoClosedApiResponse.Failure.ServerError()).Should().Be("se");
      Switch(new AutoClosedApiResponse.Failure.ClientFailure.NotFound()).Should().Be("nf");
      Switch(new AutoClosedApiResponse.Failure.ClientFailure.Unauthorized()).Should().Be("ua");

      static string Map(AutoClosedApiResponse response)
      {
         return response.Map(success: "success",
                             failureServerError: "se",
                             failureClientFailureNotFound: "nf",
                             failureClientFailureUnauthorized: "ua");
      }

      static string Switch(AutoClosedApiResponse response)
      {
         return response.Switch(success: _ => "success",
                                failureServerError: _ => "se",
                                failureClientFailureNotFound: _ => "nf",
                                failureClientFailureUnauthorized: _ => "ua");
      }
   }

   [Fact]
   public void Should_call_handler_of_stop_at_type_when_stop_at_overload_is_called()
   {
      AutoClosedApiResponseWithStopAt success = new AutoClosedApiResponseWithStopAt.Success();
      AutoClosedApiResponseWithStopAt serverError = new AutoClosedApiResponseWithStopAt.Failure.ServerError();
      AutoClosedApiResponseWithStopAt notFound = new AutoClosedApiResponseWithStopAt.Failure.ClientFailure.NotFound();
      AutoClosedApiResponseWithStopAt unauthorized = new AutoClosedApiResponseWithStopAt.Failure.ClientFailure.Unauthorized();

      success.Map(success: "success", failure: "failure").Should().Be("success");
      serverError.Map(success: "success", failure: "failure").Should().Be("failure");
      notFound.Map(success: "success", failure: "failure").Should().Be("failure");
      unauthorized.Map(success: "success", failure: "failure").Should().Be("failure");

      success.Map(success: "success", failureServerError: "se", failureClientFailure: "client").Should().Be("success");
      serverError.Map(success: "success", failureServerError: "se", failureClientFailure: "client").Should().Be("se");
      notFound.Map(success: "success", failureServerError: "se", failureClientFailure: "client").Should().Be("client");
      unauthorized.Map(success: "success", failureServerError: "se", failureClientFailure: "client").Should().Be("client");

      notFound.Switch(success: s => (AutoClosedApiResponseWithStopAt)s,
                      failure: f => f)
              .Should().BeSameAs(notFound);
   }

   [Fact]
   public void Should_fall_back_to_nearest_nested_union_when_partial_overload_has_no_handler_for_case()
   {
      AutoClosedApiResponse[] responses =
      [
         new AutoClosedApiResponse.Success(),
         new AutoClosedApiResponse.Failure.ServerError(),
         new AutoClosedApiResponse.Failure.ClientFailure.NotFound(),
         new AutoClosedApiResponse.Failure.ClientFailure.Unauthorized()
      ];

      responses.Select(r => r.MapPartially(@default: "default"))
               .Should().Equal("default", "default", "default", "default");

      responses.Select(r => r.MapPartially(@default: "default", failure: "failure"))
               .Should().Equal("default", "failure", "failure", "failure");

      responses.Select(r => r.MapPartially(@default: "default", failureClientFailure: "client"))
               .Should().Equal("default", "default", "client", "client");

      responses.Select(r => r.MapPartially(@default: "default", failure: "failure", failureClientFailure: "client"))
               .Should().Equal("default", "failure", "client", "client");

      responses.Select(r => r.MapPartially(@default: "default", failure: "failure", failureClientFailure: "client", failureClientFailureNotFound: "nf"))
               .Should().Equal("default", "failure", "nf", "client");

      // Each variant below has the handler of 'NotFound', of both nested unions and the default handler.
      // The expected values show the order: own handler, nearest nested union, outer nested union, default.
      // The fallback handlers receive the instance (and the state).
      string[] expected = ["default:Success", "failure:ServerError", "nf:NotFound", "client:Unauthorized"];

      responses.Select(r => r.SwitchPartially(@default: d => "default:" + d.GetType().Name,
                                              failure: f => "failure:" + f.GetType().Name,
                                              failureClientFailure: c => "client:" + c.GetType().Name,
                                              failureClientFailureNotFound: n => "nf:" + n.GetType().Name))
               .Should().Equal(expected);

      var actionResults = new List<string>();

      foreach (var response in responses)
      {
         response.SwitchPartially(@default: d => actionResults.Add("default:" + d.GetType().Name),
                                  failure: f => actionResults.Add("failure:" + f.GetType().Name),
                                  failureClientFailure: c => actionResults.Add("client:" + c.GetType().Name),
                                  failureClientFailureNotFound: n => actionResults.Add("nf:" + n.GetType().Name));
      }

      actionResults.Should().Equal(expected);

      responses.Select(r => r.SwitchPartially(42,
                                              @default: (state, d) => "default:" + d.GetType().Name + state,
                                              failure: (state, f) => "failure:" + f.GetType().Name + state,
                                              failureClientFailure: (state, c) => "client:" + c.GetType().Name + state,
                                              failureClientFailureNotFound: (state, n) => "nf:" + n.GetType().Name + state))
               .Should().Equal(expected.Select(e => e + "42"));

      var stateActionResults = new List<string>();

      foreach (var response in responses)
      {
         response.SwitchPartially(stateActionResults,
                                  @default: (list, d) => list.Add("default:" + d.GetType().Name),
                                  failure: (list, f) => list.Add("failure:" + f.GetType().Name),
                                  failureClientFailure: (list, c) => list.Add("client:" + c.GetType().Name),
                                  failureClientFailureNotFound: (list, n) => list.Add("nf:" + n.GetType().Name));
      }

      stateActionResults.Should().Equal(expected);
   }

   [Theory]
   [InlineData(typeof(AutoClosedShape), true)]
   [InlineData(typeof(AutoClosedResult<>), true)]
   [InlineData(typeof(AutoClosedOrderState), true)]
   [InlineData(typeof(AutoClosedApiResponse), true)]
   [InlineData(typeof(AutoClosedApiResponse.Failure), true)]
   [InlineData(typeof(AutoClosedApiResponse.Failure.ClientFailure), true)]
   [InlineData(typeof(NotClosedShape), false)]
   public void Should_declare_type_as_closed_unless_union_is_declared_abstract(Type type, bool expectedIsClosed)
   {
      var isClosed = type.GetCustomAttributesData()
                         .Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.IsClosedTypeAttribute");

      isClosed.Should().Be(expectedIsClosed);
      type.IsAbstract.Should().BeTrue();
   }

#if NET11_0_OR_GREATER
   [Fact]
   public void Should_serialize_with_type_discriminator_when_closed_type_inference_is_enabled()
   {
      var options = new JsonSerializerOptions { InferClosedTypePolymorphism = true };

      var json = JsonSerializer.Serialize<AutoClosedShape>(new AutoClosedShape.Circle(1), options);

      json.Should().Contain("\"$type\":\"Circle\"");
      JsonSerializer.Deserialize<AutoClosedShape>(json, options).Should().Be(new AutoClosedShape.Circle(1));

      JsonSerializer.Serialize<AutoClosedShape>(new AutoClosedShape.Circle(1)).Should().Be("{}");
   }

   [Fact]
   public void Should_throw_when_union_with_json_object_factory_is_serialized_with_closed_type_inference()
   {
      JsonSerializer.Serialize<AutoClosedWithFactory>(new AutoClosedWithFactory.A(1)).Should().Be("\"A1\"");

      var options = new JsonSerializerOptions { InferClosedTypePolymorphism = true };

      var act = () => JsonSerializer.Serialize<AutoClosedWithFactory>(new AutoClosedWithFactory.A(1), options);

      act.Should().Throw<NotSupportedException>();
   }

   [Fact]
   public void Should_serialize_union_with_json_object_factory_when_inference_is_disabled_by_attribute()
   {
      var options = new JsonSerializerOptions { InferClosedTypePolymorphism = true };

      var json = JsonSerializer.Serialize<AutoClosedWithFactoryAndAttribute>(new AutoClosedWithFactoryAndAttribute.A(1), options);

      json.Should().Be("\"A1\"");
      JsonSerializer.Deserialize<AutoClosedWithFactoryAndAttribute>(json, options).Should().Be(new AutoClosedWithFactoryAndAttribute.A(1));
   }
#endif
}
