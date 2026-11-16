using System.Reflection;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Thinktecture.EntityFrameworkCore.Internal;
using Thinktecture.EntityFrameworkCore.Storage.ValueConversion;
using Thinktecture.Internal;

namespace Thinktecture.EntityFrameworkCore.Conventions;

internal sealed class ThinktectureConventionsPlugin(
   Configuration configuration,
   Action<IConventionProperty>? configureSmartEnumsAndKeyedValueObjects)
   : INavigationAddedConvention,
     IPropertyAddedConvention,
     IEntityTypeAddedConvention
#if USE_PROPERTY_ELEMENT_TYPE_CHANGED_CONVENTION
     , IPropertyElementTypeChangedConvention
#endif
{
   public void ProcessEntityTypeAdded(IConventionEntityTypeBuilder entityTypeBuilder, IConventionContext<IConventionEntityTypeBuilder> context)
   {
      AddSmartEnumAndKeyedValueObjects(entityTypeBuilder.Metadata);
      AddNonKeyedValueObjectMembers(entityTypeBuilder.Metadata);
   }

   private void AddSmartEnumAndKeyedValueObjects(IConventionEntityType entity)
   {
      foreach (var propertyInfo in entity.ClrType.GetRuntimeProperties())
      {
         if (entity.IsIgnored(propertyInfo.Name))
            continue;

         var navigation = entity.FindNavigation(propertyInfo);

         if (!ReferenceEquals(navigation, null))
         {
            ProcessNavigation(navigation);
            continue;
         }

         var property = entity.FindProperty(propertyInfo);

         if (!ReferenceEquals(property, null))
         {
            ProcessProperty(property);
            continue;
         }

         if (!propertyInfo.IsCandidateProperty())
            continue;

         if (propertyInfo.PropertyType.FindMetadataForValueConverter() is not { } metadata)
            continue;

         property = entity.AddProperty(propertyInfo);

         if (!ReferenceEquals(property, null))
            SetConverterAndExecuteCallback(property, metadata);
      }
   }

   private static void AddNonKeyedValueObjectMembers(IConventionEntityType entity)
   {
      if (!entity.ClrType.TryGetAssignableMembers(out var members) || members.Count == 0)
         return;

      foreach (var member in members)
      {
         if (entity.IsIgnored(member.Name))
            continue;

         var complexProperty = entity.FindComplexProperty(member);

         // Ignore complex properties, even if it has an ObjectFactory
         if (!ReferenceEquals(complexProperty, null))
            continue;

         var property = entity.FindProperty(member);

         if (ReferenceEquals(property, null))
            entity.AddProperty(member);
      }
   }

   public void ProcessNavigationAdded(IConventionNavigationBuilder navigationBuilder, IConventionContext<IConventionNavigationBuilder> context)
   {
      ProcessNavigation(navigationBuilder.Metadata);
   }

   public void ProcessPropertyAdded(IConventionPropertyBuilder propertyBuilder, IConventionContext<IConventionPropertyBuilder> context)
   {
      ProcessProperty(propertyBuilder.Metadata);
   }

#if USE_PROPERTY_ELEMENT_TYPE_CHANGED_CONVENTION
   public void ProcessPropertyElementTypeChanged(
      IConventionPropertyBuilder propertyBuilder,
      IElementType? newElementType,
      IElementType? oldElementType,
      IConventionContext<IElementType> context)
   {
      if (propertyBuilder.Metadata.GetElementType() is { } elementType)
         ProcessElementType(propertyBuilder.Metadata, elementType);
   }
#endif

   private void ProcessElementType(IConventionProperty property, IConventionElementType elementType)
   {
      var valueConverter = elementType.GetValueConverter();

      if (!ReferenceEquals(valueConverter, null))
         return;

      if (elementType.ClrType.FindMetadataForValueConverter() is not { } metadata)
         return;

      elementType.SetValueConverter(GetValueConverter(metadata));

      // The max-length strategy must be applied to the element, not to the collection property. The collection is
      // stored as a single JSON column, so a max length on the property would constrain the whole array to the
      // length of one element and truncate the persisted JSON.
      new MaxLengthTarget(elementType).ApplyMaxLengthFromStrategy(configuration, metadata);

      // Apply legacy callback if present. It operates on the collection property, matching the previous behavior.
      configureSmartEnumsAndKeyedValueObjects?.Invoke(property);
   }

   private void ProcessNavigation(IConventionNavigation navigation)
   {
      var naviType = navigation.ClrType;

      if (naviType.FindMetadataForValueConverter() is not { } metadata)
         return;

      var property = navigation.DeclaringEntityType.Builder
                               .Property(naviType, navigation.Name)?
                               .Metadata;

      if (ReferenceEquals(property, null))
         return;

      SetConverterAndExecuteCallback(property, metadata);
   }

   private void ProcessProperty(IConventionProperty property)
   {
      var valueConverter = property.GetValueConverter();

      if (!ReferenceEquals(valueConverter, null))
         return;

      // The conversion of the property type wins over the element type: a type with an object factory can be a collection itself.
      if (property.ClrType.FindMetadataForValueConverter() is { } metadata)
      {
#if !USE_PROPERTY_ELEMENT_TYPE_CHANGED_CONVENTION
         // Entity Framework Core 11 reads a property with an element type as a JSON collection, also when the property has a value converter.
         // Therefore the property is added again as a non-collection property. The convention runs again for the new property.
         if (property.GetElementType() is { } existingElementType)
         {
            var nonCollection = property.DeclaringType.Builder.Property(property.ClrType, property.Name, setTypeConfigurationSource: false);

            // Entity Framework Core keeps a collection that the user configured explicitly. The property then stays a primitive collection.
            if (ReferenceEquals(nonCollection, null) || nonCollection.Metadata == property)
               ProcessElementType(property, existingElementType);

            return;
         }
#endif

         SetConverterAndExecuteCallback(property, metadata);
         return;
      }

      // Since Entity Framework Core 11 a primitive collection has its element type when the property is added. Before Entity Framework Core 11 this is the case when the convention runs late, so the statement must stay for all versions. `ProcessElementType` does nothing when the element already has a converter.
      if (property.GetElementType() is { } elementType)
         ProcessElementType(property, elementType);
   }

   private void SetConverterAndExecuteCallback(IConventionProperty property, ConversionMetadata metadata)
   {
      property.SetValueConverter(GetValueConverter(metadata));
      new MaxLengthTarget(property).ApplyMaxLengthFromStrategy(configuration, metadata);

      // Apply legacy callback if present
      configureSmartEnumsAndKeyedValueObjects?.Invoke(property);
   }

   private ValueConverter GetValueConverter(ConversionMetadata metadata)
   {
      return ThinktectureValueConverterFactory.Create(metadata, useConstructorForRead: configuration.UseConstructorForRead);
   }
}
