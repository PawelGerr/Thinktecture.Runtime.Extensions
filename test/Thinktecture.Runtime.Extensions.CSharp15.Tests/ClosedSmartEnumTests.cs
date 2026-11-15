namespace Thinktecture.Runtime.Tests;

// A closed Smart Enum needs derived inner types, like an abstract one. Without them the analyzer reports TTRESG084.
[SmartEnum<int>]
public closed partial class ClosedSmartEnum
{
   public static readonly ClosedSmartEnum Item1 = new DerivedItem1(1);
   public static readonly ClosedSmartEnum Item2 = new DerivedItem2(2);

   public abstract string Description { get; }

   private sealed class DerivedItem1 : ClosedSmartEnum
   {
      public override string Description => "first";

      public DerivedItem1(int key)
         : base(key)
      {
      }
   }

   private sealed class DerivedItem2 : ClosedSmartEnum
   {
      public override string Description => "second";

      public DerivedItem2(int key)
         : base(key)
      {
      }
   }
}

// The build of this project proves that the source generator does not declare a closed Smart Enum
// with derived types as 'sealed' (CS9381) and that the analyzer accepts it.
public class ClosedSmartEnumTests
{
   [Fact]
   public void Should_have_all_items_when_smart_enum_is_closed()
   {
      ClosedSmartEnum.Items.Should().Equal(ClosedSmartEnum.Item1, ClosedSmartEnum.Item2);
   }

   [Fact]
   public void Should_return_item_of_derived_type_when_getting_closed_smart_enum_by_key()
   {
      ClosedSmartEnum.Get(1).Should().BeSameAs(ClosedSmartEnum.Item1);
      ClosedSmartEnum.Get(2).Description.Should().Be("second");
   }

   [Fact]
   public void Should_call_matching_handler_when_switching_over_closed_smart_enum()
   {
      var result = ClosedSmartEnum.Item2.Switch(item1: static () => "first",
                                                item2: static () => "second");

      result.Should().Be("second");
   }
}
