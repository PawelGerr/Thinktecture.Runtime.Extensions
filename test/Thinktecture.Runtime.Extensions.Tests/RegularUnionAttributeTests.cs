using System;
using System.Linq;
using System.Reflection;

namespace Thinktecture.Runtime.Tests;

public class RegularUnionAttributeTests
{
   [Fact]
   public void Should_have_expected_defaults()
   {
      var attribute = new RegularUnionAttribute();

      attribute.SwitchMethods.Should().Be(SwitchMapMethodsGeneration.Default);
      attribute.MapMethods.Should().Be(SwitchMapMethodsGeneration.Default);
      attribute.ConversionFromValue.Should().Be(ConversionOperatorsGeneration.Implicit);
      attribute.SwitchMapStateParameterName.Should().BeNull();
      attribute.NestedUnionParameterNames.Should().Be(NestedUnionParameterNameGeneration.Default);
   }

   [Fact]
   public void Should_be_usable_on_classes_only_and_not_be_inherited()
   {
      var usage = typeof(RegularUnionAttribute).GetCustomAttribute<AttributeUsageAttribute>();

      usage.Should().NotBeNull();
      usage.ValidOn.Should().Be(AttributeTargets.Class);
      usage.Inherited.Should().BeFalse();
      usage.AllowMultiple.Should().BeFalse();
      typeof(RegularUnionAttribute).IsSealed.Should().BeTrue();
   }

   [Fact]
   public void Should_not_mark_any_union_attribute_as_obsolete()
   {
      typeof(UnionAttribute).GetCustomAttribute<ObsoleteAttribute>().Should().BeNull();
      typeof(UnionAttribute<,>).GetCustomAttribute<ObsoleteAttribute>().Should().BeNull();
      typeof(UnionAttribute<,,>).GetCustomAttribute<ObsoleteAttribute>().Should().BeNull();
      typeof(UnionAttribute<,,,>).GetCustomAttribute<ObsoleteAttribute>().Should().BeNull();
      typeof(UnionAttribute<,,,,>).GetCustomAttribute<ObsoleteAttribute>().Should().BeNull();
      typeof(AdHocUnionAttribute<,>).GetCustomAttribute<ObsoleteAttribute>().Should().BeNull();
      typeof(AdHocUnionAttribute<,,>).GetCustomAttribute<ObsoleteAttribute>().Should().BeNull();
      typeof(AdHocUnionAttribute<,,,>).GetCustomAttribute<ObsoleteAttribute>().Should().BeNull();
      typeof(AdHocUnionAttribute<,,,,>).GetCustomAttribute<ObsoleteAttribute>().Should().BeNull();
      typeof(AdHocUnionAttribute).GetCustomAttribute<ObsoleteAttribute>().Should().BeNull();
      typeof(RegularUnionAttribute).GetCustomAttribute<ObsoleteAttribute>().Should().BeNull();
   }

   [Fact]
   public void Should_have_same_properties_as_UnionAttribute_with_same_type_and_default()
   {
      var unionAttribute = new UnionAttribute();
      var attribute = new RegularUnionAttribute();

      var unionProperties = typeof(UnionAttribute).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
      unionProperties.Select(p => p.Name).Should().BeEquivalentTo("SwitchMethods", "MapMethods", "ConversionFromValue", "SwitchMapStateParameterName", "NestedUnionParameterNames");

      foreach (var unionProperty in unionProperties)
      {
         var property = typeof(RegularUnionAttribute).GetProperty(unionProperty.Name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

         property.Should().NotBeNull($"'{unionProperty.Name}' must exist on RegularUnionAttribute");
         property.PropertyType.Should().Be(unionProperty.PropertyType);
         property.CanWrite.Should().BeTrue();
         property.GetValue(attribute).Should().Be(unionProperty.GetValue(unionAttribute));
      }

      typeof(RegularUnionAttribute).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Should().HaveSameCount(unionProperties);
   }
}
