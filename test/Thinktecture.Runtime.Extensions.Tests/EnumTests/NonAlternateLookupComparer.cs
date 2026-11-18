using System;
using Thinktecture.Runtime.Tests.TestEnums;

namespace Thinktecture.Runtime.Tests.EnumTests;

// Regression tests for a string-keyed Smart Enum whose custom key equality comparer does not implement
// IAlternateEqualityComparer<ReadOnlySpan<char>, string>. The generated GetLookups must not call
// FrozenDictionary.GetAlternateLookup unconditionally, because that call throws InvalidOperationException for
// such a comparer, and the caching Lazy then makes every member (Items/Get/TryGet) fail permanently.
public class NonAlternateLookupComparer
{
   [Fact]
   public void Should_expose_items_without_throwing()
   {
      SmartEnum_StringBased_WithNonAlternateLookupComparer.Items.Should()
                                                          .HaveCount(2)
                                                          .And.Contain(SmartEnum_StringBased_WithNonAlternateLookupComparer.Item1)
                                                          .And.Contain(SmartEnum_StringBased_WithNonAlternateLookupComparer.Item2);
   }

   [Fact]
   public void Should_get_item_by_string_key()
   {
      SmartEnum_StringBased_WithNonAlternateLookupComparer.Get("Item1")
                                                          .Should().Be(SmartEnum_StringBased_WithNonAlternateLookupComparer.Item1);
   }

   [Fact]
   public void Should_try_get_item_by_string_key()
   {
      SmartEnum_StringBased_WithNonAlternateLookupComparer.TryGet("Item2", out var item).Should().BeTrue();
      item.Should().Be(SmartEnum_StringBased_WithNonAlternateLookupComparer.Item2);
   }

   [Fact]
   public void Should_return_false_from_try_get_for_unknown_string_key()
   {
      SmartEnum_StringBased_WithNonAlternateLookupComparer.TryGet("unknown", out var item).Should().BeFalse();
      item.Should().BeNull();
   }

   [Fact]
   public void Should_get_item_by_ReadOnlySpanOfChar()
   {
      SmartEnum_StringBased_WithNonAlternateLookupComparer.Get("Item1".AsSpan())
                                                          .Should().Be(SmartEnum_StringBased_WithNonAlternateLookupComparer.Item1);
   }

   [Fact]
   public void Should_try_get_item_by_ReadOnlySpanOfChar()
   {
      SmartEnum_StringBased_WithNonAlternateLookupComparer.TryGet("Item2".AsSpan(), out var item).Should().BeTrue();
      item.Should().Be(SmartEnum_StringBased_WithNonAlternateLookupComparer.Item2);
   }

   [Fact]
   public void Should_return_false_from_try_get_by_ReadOnlySpanOfChar_for_unknown_key()
   {
      SmartEnum_StringBased_WithNonAlternateLookupComparer.TryGet("unknown".AsSpan(), out var item).Should().BeFalse();
      item.Should().BeNull();
   }
}
