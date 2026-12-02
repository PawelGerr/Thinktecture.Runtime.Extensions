using Thinktecture.Internal;

// The unions in this file have no modifier. The source generator declares them as 'closed', because the project
// compiles as C# 15. A closed union may have cases that are declared outside of the union type.

namespace Thinktecture.Runtime.Tests.OutsideCases.Shapes
{
   [RegularUnion]
   public partial record Shape(string Name);

   public sealed record Circle(string Name, double Radius) : Shape(Name);

   public sealed record Rectangle(string Name, double Width, double Height) : Shape(Name);
}

namespace Thinktecture.Runtime.Tests.OutsideCases.Results
{
   [RegularUnion]
   public partial class Result
   {
      public sealed class Success : Result;

      public closed class Failure : Result
      {
         public sealed class Timeout : Failure;
      }
   }

   public sealed class NotFound : Result.Failure;

   public static class Errors
   {
      public sealed class Unauthorized : Result;
   }
}

namespace Thinktecture.Runtime.Tests.OutsideCases.Animals
{
   [RegularUnion]
   public partial class Animal;

   public sealed class Dog : Animal;

   public sealed class Cat : Animal;
}

namespace Thinktecture.Runtime.Tests.OutsideCases.Conversions
{
   [RegularUnion]
   public partial class Payload
   {
      public sealed class A : Payload
      {
         public string Text { get; }

         public A(string text)
         {
            Text = text;
         }
      }
   }

   public sealed class B : Payload
   {
      public int Number { get; }

      public B(int number)
      {
         Number = number;
      }
   }
}

namespace Thinktecture.Runtime.Tests.OutsideCases.Orders
{
   // The intermediate 'Placed' is a record with a user-written 'closed' and no own attribute.
   // A closed intermediate is exempt from TTRESG054 and TTRESG055, so it may have nested cases.
   [RegularUnion]
   public partial record Order
   {
      public sealed record Draft : Order;

      public closed record Placed : Order
      {
         public sealed record Paid : Placed;

         public sealed record Shipped : Placed;
      }
   }
}

namespace Thinktecture.Runtime.Tests
{
   // Every switch expression in this class has no discard arm. The project treats CS8509 as an error,
   // so the build proves that the compiler treats the unions with outside cases as closed.
   public class OutsideCaseRegularUnionTests
   {
      [Fact]
      public void Should_return_branch_of_each_case_when_positional_record_union_has_outside_cases()
      {
         OutsideCases.Shapes.Shape circle = new OutsideCases.Shapes.Circle("c", 1);
         OutsideCases.Shapes.Shape rectangle = new OutsideCases.Shapes.Rectangle("r", 2, 3);

         circle.Switch(circle: c => "circle " + c.Radius, rectangle: r => "rectangle " + r.Width).Should().Be("circle 1");
         rectangle.Switch(circle: c => "circle " + c.Radius, rectangle: r => "rectangle " + r.Width).Should().Be("rectangle 2");

         circle.Map(circle: "circle", rectangle: "rectangle").Should().Be("circle");
         rectangle.Map(circle: "circle", rectangle: "rectangle").Should().Be("rectangle");
      }

      [Fact]
      public void Should_set_name_through_primary_constructor_when_union_is_positional_record()
      {
         new OutsideCases.Shapes.Circle("c", 1).Name.Should().Be("c");
         new OutsideCases.Shapes.Rectangle("r", 2, 3).Name.Should().Be("r");
      }

      [Fact]
      public void Should_return_branch_of_each_case_when_union_has_nested_and_outside_cases()
      {
         OutsideCases.Results.Result[] results =
         [
            new OutsideCases.Results.Result.Success(),
            new OutsideCases.Results.Result.Failure.Timeout(),
            new OutsideCases.Results.Errors.Unauthorized(),
            new OutsideCases.Results.NotFound()
         ];

         string[] expected = ["success", "timeout", "unauthorized", "not found"];

         for (var i = 0; i < results.Length; i++)
         {
            results[i].Switch(success: _ => "success",
                              failureTimeout: _ => "timeout",
                              errorsUnauthorized: _ => "unauthorized",
                              notFound: _ => "not found")
                      .Should().Be(expected[i]);

            results[i].Map(success: "success",
                           failureTimeout: "timeout",
                           errorsUnauthorized: "unauthorized",
                           notFound: "not found")
                      .Should().Be(expected[i]);
         }
      }

      [Fact]
      public void Should_execute_action_of_each_case_when_union_has_nested_and_outside_cases()
      {
         string? called = null;

         new OutsideCases.Results.NotFound().Switch(success: _ => { called = "success"; },
                                                    failureTimeout: _ => { called = "timeout"; },
                                                    errorsUnauthorized: _ => { called = "unauthorized"; },
                                                    notFound: _ => { called = "not found"; });

         called.Should().Be("not found");
      }

      [Fact]
      public void Should_return_branch_of_each_case_when_union_has_outside_cases_only()
      {
         OutsideCases.Animals.Animal cat = new OutsideCases.Animals.Cat();
         OutsideCases.Animals.Animal dog = new OutsideCases.Animals.Dog();

         cat.Switch(cat: _ => "cat", dog: _ => "dog").Should().Be("cat");
         dog.Switch(cat: _ => "cat", dog: _ => "dog").Should().Be("dog");

         cat.Map(cat: "cat", dog: "dog").Should().Be("cat");
         dog.Map(cat: "cat", dog: "dog").Should().Be("dog");
      }

      [Fact]
      public void Should_list_nested_cases_before_outside_cases_in_metadata()
      {
         var metadata = MetadataLookup.Find(typeof(OutsideCases.Results.Result));

         metadata.Should().BeOfType<Metadata.RegularUnion>()
                 .Which.TypeMembers.Should().Equal(
                    typeof(OutsideCases.Results.Result.Success),
                    typeof(OutsideCases.Results.Result.Failure),
                    typeof(OutsideCases.Results.Result.Failure.Timeout),
                    typeof(OutsideCases.Results.Errors.Unauthorized),
                    typeof(OutsideCases.Results.NotFound));
      }

      [Fact]
      public void Should_match_every_case_in_switch_expression_without_discard_when_union_has_nested_and_outside_cases()
      {
         Describe(new OutsideCases.Results.Result.Success()).Should().Be("success");
         Describe(new OutsideCases.Results.Result.Failure.Timeout()).Should().Be("timeout");
         Describe(new OutsideCases.Results.Errors.Unauthorized()).Should().Be("unauthorized");
         Describe(new OutsideCases.Results.NotFound()).Should().Be("not found");

         static string Describe(OutsideCases.Results.Result result)
         {
            return result switch
            {
               OutsideCases.Results.Result.Success => "success",
               OutsideCases.Results.Result.Failure.Timeout => "timeout",
               OutsideCases.Results.Errors.Unauthorized => "unauthorized",
               OutsideCases.Results.NotFound => "not found"
            };
         }
      }

      [Fact]
      public void Should_match_every_case_in_switch_expression_without_discard_when_union_has_outside_cases_only()
      {
         Describe(new OutsideCases.Animals.Cat()).Should().Be("cat");
         Describe(new OutsideCases.Animals.Dog()).Should().Be("dog");

         static string Describe(OutsideCases.Animals.Animal animal)
         {
            return animal switch
            {
               OutsideCases.Animals.Cat => "cat",
               OutsideCases.Animals.Dog => "dog"
            };
         }
      }

      [Fact]
      public void Should_convert_implicitly_when_nested_and_outside_case_have_single_argument_constructors()
      {
         OutsideCases.Conversions.Payload fromString = "text";
         OutsideCases.Conversions.Payload fromInt = 42;

         fromString.Should().BeOfType<OutsideCases.Conversions.Payload.A>()
                   .Which.Text.Should().Be("text");
         fromInt.Should().BeOfType<OutsideCases.Conversions.B>()
                .Which.Number.Should().Be(42);
      }

      [Fact]
      public void Should_return_branch_of_each_case_when_closed_record_intermediate_has_nested_cases()
      {
         OutsideCases.Orders.Order[] orders =
         [
            new OutsideCases.Orders.Order.Draft(),
            new OutsideCases.Orders.Order.Placed.Paid(),
            new OutsideCases.Orders.Order.Placed.Shipped()
         ];

         string[] expected = ["draft", "paid", "shipped"];

         for (var i = 0; i < orders.Length; i++)
         {
            orders[i].Switch(draft: _ => "draft",
                             placedPaid: _ => "paid",
                             placedShipped: _ => "shipped")
                     .Should().Be(expected[i]);

            orders[i].Map(draft: "draft",
                          placedPaid: "paid",
                          placedShipped: "shipped")
                     .Should().Be(expected[i]);
         }
      }
   }
}
