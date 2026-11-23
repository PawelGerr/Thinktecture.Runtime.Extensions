using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using Thinktecture.Internal;
using Thinktecture.Swashbuckle.Internal.AdHocUnions;
using Thinktecture.Swashbuckle.Internal.ComplexValueObjects;
using Thinktecture.Swashbuckle.Internal.KeyedValueObjects;
using Thinktecture.Swashbuckle.Internal.SmartEnums;

namespace Thinktecture.Swashbuckle.Internal;

/// <summary>
/// This is an internal API that supports the Thinktecture.Runtime.Extensions infrastructure and not subject to
/// the same compatibility standards as public APIs. It may be changed or removed without notice in
/// any release. You should only use it directly in your code with extreme caution and knowing that
/// doing so can result in application failures when updating to a new Thinktecture.Runtime.Extensions release.
/// </summary>
public class ThinktectureSchemaFilter : ISchemaFilter
{
   private readonly IKeylessSmartEnumSchemaFilter _keylessSmartEnumSchemaFilter;
   private readonly ISmartEnumSchemaFilter _smartEnumSchemaFilter;
   private readonly IKeyedValueObjectSchemaFilter _keyedValueObjectSchemaFilter;
   private readonly IComplexValueObjectSchemaFilter _complexValueObjectSchemaFilter;
   private readonly IAdHocUnionSchemaFilter _adHocUnionSchemaFilter;
   private readonly IRegularUnionSchemaFilter _regularUnionSchemaFilter;
   private readonly SwaggerGenOptions _swaggerGenOptions;
   private readonly Lazy<bool> _documentNewtonsoftJsonSerialization;

   /// <summary>
   /// This is an internal API that supports the Thinktecture.Runtime.Extensions infrastructure and not subject to
   /// the same compatibility standards as public APIs. It may be changed or removed without notice in
   /// any release. You should only use it directly in your code with extreme caution and knowing that
   /// doing so can result in application failures when updating to a new Thinktecture.Runtime.Extensions release.
   /// </summary>
   public ThinktectureSchemaFilter(
      IServiceProvider serviceProvider,
      IKeylessSmartEnumSchemaFilter keylessSmartEnumSchemaFilter,
      IKeyedValueObjectSchemaFilter keyedValueObjectSchemaFilter,
      IComplexValueObjectSchemaFilter complexValueObjectSchemaFilter,
      IAdHocUnionSchemaFilter adHocUnionSchemaFilter,
      IRegularUnionSchemaFilter regularUnionSchemaFilter,
      IOptions<ThinktectureSchemaFilterOptions> options,
      SwaggerGenOptions swaggerGenOptions)
   {
      _smartEnumSchemaFilter = options.Value.SmartEnumSchemaFilter.CreateSchemaFilter(serviceProvider);
      _keylessSmartEnumSchemaFilter = keylessSmartEnumSchemaFilter;
      _keyedValueObjectSchemaFilter = keyedValueObjectSchemaFilter;
      _complexValueObjectSchemaFilter = complexValueObjectSchemaFilter;
      _adHocUnionSchemaFilter = adHocUnionSchemaFilter;
      _regularUnionSchemaFilter = regularUnionSchemaFilter;
      _swaggerGenOptions = swaggerGenOptions;

      // Must not be evaluated in the constructor. The filter is created while SwaggerGenOptions are being configured,
      // and since Swashbuckle 10.3 resolving ISerializerDataContractResolver reads SchemaGeneratorOptions, which are
      // configured from SwaggerGenOptions. An eager lookup re-enters that configuration endlessly.
      _documentNewtonsoftJsonSerialization = new Lazy<bool>(() => IsNewtonsoftDataContractResolverRegistered(serviceProvider));
   }

   internal static bool IsNewtonsoftDataContractResolverRegistered(IServiceProvider serviceProvider)
   {
      // Swashbuckle.AspNetCore.Newtonsoft (services.AddSwaggerGenNewtonsoftSupport()) replaces the default
      // System.Text.Json-based ISerializerDataContractResolver with its NewtonsoftDataContractResolver.
      // The type is matched by name (including base types) because this project does not reference that package.
      for (var type = serviceProvider.GetService<ISerializerDataContractResolver>()?.GetType(); !ReferenceEquals(type, null); type = type.BaseType)
      {
         if (type.FullName == "Swashbuckle.AspNetCore.Newtonsoft.NewtonsoftDataContractResolver")
            return true;
      }

      return false;
   }

   /// <inheritdoc />
   public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
   {
      // Handle types only, not members or parameters
      if (!ReferenceEquals(context.MemberInfo, null) || !ReferenceEquals(context.ParameterInfo, null))
         return;

      if (schema is not OpenApiSchema openApiSchema)
         return;

      if (TryHandleModelBoundType(openApiSchema, context))
         return;

      if (TryHandleTypeWithObjectFactory(openApiSchema, context))
         return;

      var metadata = MetadataLookup.Find(context.Type);

      metadata?.Switch(
         (Filter: this, openApiSchema, context),
         keylessSmartEnum: static (state, smartEnumMetadata) => state.Filter.Apply(state.openApiSchema, state.context, smartEnumMetadata),
         keyedSmartEnum: static (state, smartEnumMetadata) => state.Filter.Apply(state.openApiSchema, state.context, smartEnumMetadata),
         keyedValueObject: static (state, keyedValueObjectMetadata) => state.Filter.Apply(state.openApiSchema, state.context, keyedValueObjectMetadata),
         complexValueObject: static (state, complexValueObjectMetadata) => state.Filter.Apply(state.openApiSchema, state.context, complexValueObjectMetadata),
         adHocUnion: static (state, adHocUnionMetadata) => state.Filter.Apply(state.openApiSchema, state.context, adHocUnionMetadata),
         regularUnion: static (state, regularUnionMetadata) => state.Filter.Apply(state.openApiSchema, state.context, regularUnionMetadata));
   }

   internal static Type GetSerializationType(Type type, bool documentNewtonsoftJsonSerialization)
   {
      // Swashbuckle documents the System.Text.Json wire format by default. Prefer an object factory flagged for
      // System.Text.Json so the documented schema matches the actual payload. A Newtonsoft.Json factory is only
      // consulted when Swashbuckle.AspNetCore.Newtonsoft is registered (see IsNewtonsoftDataContractResolverRegistered),
      // because only then does the documented pipeline actually serialize with Newtonsoft.Json.
      // Both lookups exclude ref-struct-based factories, mirroring ThinktectureJsonConverterFactory and
      // ThinktectureNewtonsoftJsonConverterFactory, which cannot use a ref struct as the generic key argument and
      // serialize via the key instead. The System.Text.Json lookup keeps ReadOnlySpan<char> because a span-based
      // System.Text.Json converter does exist for it; its wire format is documented as "string" below.
      // For a type with neither metadata nor object factories both lookups run a reflection scan (MetadataLookup
      // deliberately does not cache the not-found case); this is bounded by Swagger document generation and therefore
      // accepted.
      var metadata = MetadataLookup.FindMetadataForConversion(
         type,
         f => (!f.ValueType.IsByRefLike || f.ValueType == typeof(ReadOnlySpan<char>))
              && f.UseForSerialization.HasSerializationFramework(SerializationFrameworks.SystemTextJson),
         _ => false);

      if (metadata is null && documentNewtonsoftJsonSerialization)
      {
         metadata = MetadataLookup.FindMetadataForConversion(
            type,
            f => !f.ValueType.IsByRefLike && f.UseForSerialization.HasSerializationFramework(SerializationFrameworks.NewtonsoftJson),
            _ => false);
      }

      if (metadata is null)
         return type;

      // A ReadOnlySpan<char>-based object factory serializes as a JSON string, so use "string" as the schema type.
      // ReadOnlySpan<char> itself is a ref struct and cannot be handed to the Swashbuckle schema generator.
      var serializationType = metadata.Value.KeyType == typeof(ReadOnlySpan<char>)
                                 ? typeof(string)
                                 : metadata.Value.KeyType;

      return type.NormalizeStructType(serializationType);
   }

   private bool TryHandleTypeWithObjectFactory(
      OpenApiSchema schema,
      SchemaFilterContext context)
   {
      var serializationType = GetSerializationType(context.Type, _documentNewtonsoftJsonSerialization.Value);

      // Return to prevent infinite recursion
      if (context.Type == serializationType)
         return false;

      var newSchema = context.SchemaGenerator.GenerateSchema(serializationType, context.SchemaRepository);
      CopyProperties(newSchema, schema);

      return true;
   }

   private bool TryHandleModelBoundType(
      OpenApiSchema schema,
      SchemaFilterContext context)
   {
      var type = context.Type;

      if (!type.IsGenericType)
         return false;

      var genericTypeDefinition = type.IsGenericTypeDefinition
                                     ? type
                                     : type.GetGenericTypeDefinition();

      if (genericTypeDefinition != typeof(BoundParameter<,>))
         return false;

      var originalType = type.GetGenericArguments()[0];
      type = type.GetGenericArguments()[1];

      if (type == context.Type)
         return false;

      var underlyingTypeSchema = context.SchemaGenerator.GenerateSchema(type, context.SchemaRepository);
      CopyProperties(underlyingTypeSchema, schema);

      var originalTypeSchema = context.SchemaGenerator.GenerateSchema(originalType, context.SchemaRepository);

      if (originalTypeSchema is not OpenApiSchemaReference originalTypeSchemaReference
          || ReferenceEquals(originalTypeSchemaReference.Reference.Id, null)
          || context.SchemaRepository.Schemas.TryGetValue(originalTypeSchemaReference.Reference.Id, out originalTypeSchema))
      {
         // We want to keep the original schema's title and description
         schema.Title = String.IsNullOrWhiteSpace(originalTypeSchema.Title) ? schema.Title : originalTypeSchema.Title;
         schema.Description = String.IsNullOrWhiteSpace(originalTypeSchema.Description) ? schema.Description : originalTypeSchema.Description;
      }

      return true;
   }

   private void CopyProperties(IOpenApiSchema sourceSchema, OpenApiSchema targetSchema)
   {
      // We want to keep the original schema's title and description
      targetSchema.Title = String.IsNullOrWhiteSpace(targetSchema.Title) ? sourceSchema.Title : targetSchema.Title;
      targetSchema.Description = String.IsNullOrWhiteSpace(targetSchema.Description) ? sourceSchema.Description : targetSchema.Description;

      targetSchema.Type = sourceSchema.Type;
      targetSchema.Format = sourceSchema.Format;
      targetSchema.Maximum = sourceSchema.Maximum;
      targetSchema.ExclusiveMaximum = sourceSchema.ExclusiveMaximum;
      targetSchema.Minimum = sourceSchema.Minimum;
      targetSchema.ExclusiveMinimum = sourceSchema.ExclusiveMinimum;
      targetSchema.MaxLength = sourceSchema.MaxLength;
      targetSchema.MinLength = sourceSchema.MinLength;
      targetSchema.Pattern = sourceSchema.Pattern;
      targetSchema.MultipleOf = sourceSchema.MultipleOf;
      targetSchema.Default = sourceSchema.Default;

      // Since Microsoft.OpenApi 2.11, even an assignment of null marks "Const" as set.
      // Such a schema is serialized with "const": null (OpenAPI 3.1) or "enum": [null] (OpenAPI 3.0).
      if (!ReferenceEquals(sourceSchema.Const, null))
         targetSchema.Const = sourceSchema.Const;

      targetSchema.ReadOnly = sourceSchema.ReadOnly;
      targetSchema.WriteOnly = sourceSchema.WriteOnly;
      targetSchema.AllOf = sourceSchema.AllOf != null ? new List<IOpenApiSchema>(sourceSchema.AllOf) : null;
      targetSchema.OneOf = sourceSchema.OneOf != null ? new List<IOpenApiSchema>(sourceSchema.OneOf) : null;
      targetSchema.AnyOf = sourceSchema.AnyOf != null ? new List<IOpenApiSchema>(sourceSchema.AnyOf) : null;
      targetSchema.Not = sourceSchema.Not;
      targetSchema.Required = sourceSchema.Required != null ? new SortedSet<string>(sourceSchema.Required) : null;
      targetSchema.Items = sourceSchema.Items;
      targetSchema.MaxItems = sourceSchema.MaxItems;
      targetSchema.MinItems = sourceSchema.MinItems;
      targetSchema.UniqueItems = sourceSchema.UniqueItems;
      targetSchema.Properties = sourceSchema.Properties != null ? new Dictionary<string, IOpenApiSchema>(sourceSchema.Properties) : null;
      targetSchema.MaxProperties = sourceSchema.MaxProperties;
      targetSchema.MinProperties = sourceSchema.MinProperties;
      targetSchema.AdditionalPropertiesAllowed = sourceSchema.AdditionalPropertiesAllowed;
      targetSchema.AdditionalProperties = sourceSchema.AdditionalProperties;
      targetSchema.Discriminator = sourceSchema.Discriminator;
      targetSchema.Example = sourceSchema.Example;
      targetSchema.Enum = sourceSchema.Enum != null ? new List<JsonNode>(sourceSchema.Enum) : null;
      targetSchema.ExternalDocs = sourceSchema.ExternalDocs;
      targetSchema.Deprecated = sourceSchema.Deprecated;
      targetSchema.Xml = sourceSchema.Xml;
      targetSchema.Extensions = sourceSchema.Extensions != null ? new Dictionary<string, IOpenApiExtension>(sourceSchema.Extensions) : null;
      targetSchema.Comment = sourceSchema.Comment;

      // Following members are not copied:
      // * Id
      // * Definitions
      // * DependentRequired
      // * DynamicAnchor
      // * DynamicRef
      // * Examples
      // * Metadata
      // * PatternProperties
      // * Schema
      // * UnevaluatedProperties
      // * UnrecognizedKeywords
      // * Vocabulary
   }

   private void Apply(
      OpenApiSchema schema,
      SchemaFilterContext context,
      Metadata.KeylessSmartEnum metadata)
   {
      _keylessSmartEnumSchemaFilter.Apply(schema, context);
   }

   private void Apply(
      OpenApiSchema schema,
      SchemaFilterContext context,
      Metadata.Keyed.SmartEnum metadata)
   {
      if (_smartEnumSchemaFilter is IInternalSmartEnumSchemaFilter internalFilter)
      {
         internalFilter.Apply(schema, context, metadata);
      }
      else
      {
         _smartEnumSchemaFilter.Apply(schema, context);
      }
   }

   private void Apply(
      OpenApiSchema schema,
      SchemaFilterContext context,
      Metadata.Keyed.ValueObject metadata)
   {
      if (_keyedValueObjectSchemaFilter is IInternalKeyedValueObjectSchemaFilter internalFilter)
      {
         internalFilter.Apply(schema, context, metadata);
      }
      else
      {
         _keyedValueObjectSchemaFilter.Apply(schema, context);
      }
   }

   private void Apply(
      OpenApiSchema schema,
      SchemaFilterContext context,
      Metadata.ComplexValueObject metadata)
   {
      if (_complexValueObjectSchemaFilter is IInternalComplexValueObjectSchemaFilter internalFilter)
      {
         internalFilter.Apply(schema, context, metadata);
      }
      else
      {
         _complexValueObjectSchemaFilter.Apply(schema, context);
      }
   }

   private void Apply(
      OpenApiSchema schema,
      SchemaFilterContext context,
      Metadata.AdHocUnion metadata)
   {
      if (_adHocUnionSchemaFilter is IInternalAdHocUnionSchemaFilter internalFilter)
      {
         internalFilter.Apply(schema, context, metadata);
      }
      else
      {
         _adHocUnionSchemaFilter.Apply(schema, context);
      }
   }

   private void Apply(
      OpenApiSchema schema,
      SchemaFilterContext context,
      Metadata.RegularUnion metadata)
   {
      _regularUnionSchemaFilter.Apply(schema, context);
   }
}
