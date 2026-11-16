using System;
using System.Linq;
using System.Reflection;

namespace Thinktecture.Runtime.Tests;

// The tests of this class compare the generic UnionAttribute with the generic AdHocUnionAttribute.
public class GenericUnionAttributeTests
{
   public static readonly TheoryData<Type, Type, string> Attributes = new()
                                                                      {
                                                                         { typeof(UnionAttribute<,>), typeof(AdHocUnionAttribute<,>), "T1, T2" },
                                                                         { typeof(UnionAttribute<,,>), typeof(AdHocUnionAttribute<,,>), "T1, T2, T3" },
                                                                         { typeof(UnionAttribute<,,,>), typeof(AdHocUnionAttribute<,,,>), "T1, T2, T3, T4" },
                                                                         { typeof(UnionAttribute<,,,,>), typeof(AdHocUnionAttribute<,,,,>), "T1, T2, T3, T4, T5" }
                                                                      };

   [Theory]
   [MemberData(nameof(Attributes))]
   public void Should_have_same_shape_as_generic_UnionAttribute(Type unionType, Type adHocUnionType, string typeParameters)
   {
      adHocUnionType.IsSealed.Should().BeTrue();
      adHocUnionType.BaseType.Should().Be(typeof(UnionAttributeBase));
      unionType.BaseType.Should().Be(typeof(UnionAttributeBase));
      adHocUnionType.GetGenericArguments().Select(t => t.Name).Should().Equal(typeParameters.Split(", "));

      var usage = adHocUnionType.GetCustomAttribute<AttributeUsageAttribute>();
      var unionUsage = unionType.GetCustomAttribute<AttributeUsageAttribute>();

      usage.Should().NotBeNull();
      usage.ValidOn.Should().Be(AttributeTargets.Class | AttributeTargets.Struct);
      usage.Inherited.Should().BeFalse();
      usage.AllowMultiple.Should().BeFalse();
      unionUsage.Should().NotBeNull();
      unionUsage.ValidOn.Should().Be(usage.ValidOn);
      unionUsage.Inherited.Should().Be(usage.Inherited);
      unionUsage.AllowMultiple.Should().Be(usage.AllowMultiple);
   }

   [Theory]
   [MemberData(nameof(Attributes))]
   public void Should_have_same_properties_as_generic_UnionAttribute_with_same_type_and_default(Type unionType, Type adHocUnionType, string typeParameters)
   {
      var arity = typeParameters.Split(", ").Length;
      Type[] allTypeArguments = [typeof(string), typeof(int), typeof(IFormattable), typeof(Guid), typeof(object)];
      Type[] typeArguments = [.. allTypeArguments.Take(arity)];

      var unionAttribute = Activator.CreateInstance(unionType.MakeGenericType(typeArguments))!;
      var attribute = Activator.CreateInstance(adHocUnionType.MakeGenericType(typeArguments))!;

      // Public instance properties including the ones of 'UnionAttributeBase'; 'TypeId' comes from 'Attribute' and differs by design.
      var unionProperties = unionAttribute.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.Name != nameof(Attribute.TypeId)).ToList();
      var properties = attribute.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.Name != nameof(Attribute.TypeId)).ToList();

      properties.Select(p => p.Name).Should().BeEquivalentTo(unionProperties.Select(p => p.Name));
      unionProperties.Should().HaveCountGreaterThanOrEqualTo(15 + 3 * arity);

      foreach (var unionProperty in unionProperties)
      {
         var property = properties.Single(p => p.Name == unionProperty.Name);

         property.PropertyType.Should().Be(unionProperty.PropertyType);
         property.CanWrite.Should().Be(unionProperty.CanWrite);
         property.GetValue(attribute).Should().Be(unionProperty.GetValue(unionAttribute), $"default of '{unionProperty.Name}'");
      }
   }

   [Fact]
   public void Should_apply_stateless_cascade_in_generic_UnionAttribute()
   {
      new UnionAttribute<IFormattable, int> { T1IsStateless = true, T2IsStateless = true }.T1IsNullableReferenceType.Should().BeTrue();
      new UnionAttribute<IFormattable, int> { T1IsStateless = true, T2IsStateless = true }.T2IsNullableReferenceType.Should().BeFalse();
      new UnionAttribute<int, string, bool, char, IFormattable> { T5IsStateless = true }.T5IsNullableReferenceType.Should().BeTrue();
   }
}
