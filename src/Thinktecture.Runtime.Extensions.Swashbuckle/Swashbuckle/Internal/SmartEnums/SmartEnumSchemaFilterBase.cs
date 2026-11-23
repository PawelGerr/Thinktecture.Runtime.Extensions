using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using Thinktecture.Internal;

namespace Thinktecture.Swashbuckle.Internal.SmartEnums;

/// <summary>
/// This is an internal API that supports the Thinktecture.Runtime.Extensions infrastructure and not subject to
/// the same compatibility standards as public APIs. It may be changed or removed without notice in
/// any release. You should only use it directly in your code with extreme caution and knowing that
/// doing so can result in application failures when updating to a new Thinktecture.Runtime.Extensions release.
/// </summary>
public abstract class SmartEnumSchemaFilterBase : IInternalSmartEnumSchemaFilter
{
   private readonly IOpenApiValueFactoryProvider _valueFactoryProvider;
   private readonly ISmartEnumSchemaExtension _extension;
   private readonly OrphanKeyTypeSchemaRegistry _orphanKeyTypeSchemaRegistry;
   private readonly bool _clearAllOf;

   /// <summary>
   /// This is an internal API that supports the Thinktecture.Runtime.Extensions infrastructure and not subject to
   /// the same compatibility standards as public APIs. It may be changed or removed without notice in
   /// any release. You should only use it directly in your code with extreme caution and knowing that
   /// doing so can result in application failures when updating to a new Thinktecture.Runtime.Extensions release.
   /// </summary>
   protected SmartEnumSchemaFilterBase(
      IServiceProvider serviceProvider,
      IOpenApiValueFactoryProvider valueFactoryProvider,
      IOptions<ThinktectureSchemaFilterOptions> options)
   {
      _valueFactoryProvider = valueFactoryProvider;
      _extension = options.Value.SmartEnumSchemaExtension.CreateSchemaExtension(serviceProvider);
      _orphanKeyTypeSchemaRegistry = serviceProvider.GetRequiredService<OrphanKeyTypeSchemaRegistry>();
      _clearAllOf = options.Value.ClearAllOfOnKeyedTypes;
   }

   /// <inheritdoc />
   public void Apply(OpenApiSchema schema, SchemaFilterContext context)
   {
      if (MetadataLookup.Find(context.Type) is not Metadata.Keyed.SmartEnum metadata)
         throw new InvalidOperationException($"The type '{context.Type.FullName}' is not a Smart Enum.");

      Apply(schema, context, metadata);
   }

   /// <inheritdoc />
   public void Apply(OpenApiSchema schema, SchemaFilterContext context, Metadata.Keyed.SmartEnum metadata)
   {
      schema.Properties?.Clear();
      schema.Required?.Clear();

      if (_clearAllOf)
         schema.AllOf?.Clear();

      var items = GetItems(metadata.Type, metadata.KeyType, metadata.Items.Value);

      SetItems(schema, items);

      // Resolve the key schema (an enum key is resolved to its referenced component so the real wire
      // representation is used). The "enum" values themselves are set separately (see "SetItems") and already
      // honor the configured representation (numeric vs. string).
      var keySchema = KeySchemaResolver.Resolve(context, metadata.KeyType, out var keyTypeComponentId);

      // Swashbuckle walks the Smart Enum's public "Key" property while generating the type and registers a
      // componentized key type (e.g. an enum) in the main repository before this filter runs. Clearing the
      // properties above leaves that component orphaned. Record it so it can be removed afterwards if it ends
      // up unreferenced (see "RemoveOrphanedKeyTypeSchemasDocumentFilter").
      if (!ReferenceEquals(keyTypeComponentId, null))
         _orphanKeyTypeSchemaRegistry.Register(context.SchemaRepository, keyTypeComponentId);

      CopyPropertiesFromKeyTypeSchema(schema, context, keySchema);

      _extension.Apply(schema, context, items);
   }

   /// <summary>
   /// This is an internal API that supports the Thinktecture.Runtime.Extensions infrastructure and not subject to
   /// the same compatibility standards as public APIs. It may be changed or removed without notice in
   /// any release. You should only use it directly in your code with extreme caution and knowing that
   /// doing so can result in application failures when updating to a new Thinktecture.Runtime.Extensions release.
   /// </summary>
   protected abstract void SetItems(OpenApiSchema schema, IReadOnlyList<SmartEnumItem> items);

   /// <summary>
   /// This is an internal API that supports the Thinktecture.Runtime.Extensions infrastructure and not subject to
   /// the same compatibility standards as public APIs. It may be changed or removed without notice in
   /// any release. You should only use it directly in your code with extreme caution and knowing that
   /// doing so can result in application failures when updating to a new Thinktecture.Runtime.Extensions release.
   /// </summary>
   protected static OpenApiSchema CreateItemSchema(SmartEnumItem item)
   {
      var itemSchema = new OpenApiSchema
                       {
                          Title = item.Item.ToString()
                       };

      // "OpenApiSchema.Const" is typed as "string". Assigning it for a non-string key (for example an "int") would
      // emit a quoted JSON string like "1" that contradicts the "integer" schema type. For a string key the "const"
      // keyword keeps the existing, precise output. For every other key type a single-value "enum" (an
      // "IList<JsonNode>") preserves the real JSON type, for example the number 1 instead of the string "1".
      if (item.OpenApiValue is JsonValue value && value.TryGetValue<string>(out var stringValue))
      {
         itemSchema.Const = stringValue;
      }
      else
      {
         itemSchema.Enum = [item.OpenApiValue];
      }

      return itemSchema;
   }

   /// <summary>
   /// Creates a list of OpenAPI values for the items of a Smart Enum.
   /// </summary>
   /// <param name="type">The type of the Smart Enum.</param>
   /// <param name="keyType">The key type of the Smart Enum.</param>
   /// <param name="items">The collection of items available in the Smart Enum.</param>
   /// <returns>A list of OpenAPI values representing the Smart Enum items.</returns>
   /// <exception cref="NotSupportedException">Thrown when the key type is not supported.</exception>
   protected virtual IReadOnlyList<SmartEnumItem> GetItems(
      Type type,
      Type keyType,
      IReadOnlyList<SmartEnumItemMetadata> items)
   {
      var (valueFactory, keySelector) = DetermineValueFactoryAndKeySelector(type, keyType);

      return items.Select(item =>
                  {
                     var key = keySelector(item.Item);
                     var value = valueFactory.CreateOpenApiValue(key)
                                 ?? throw new InvalidOperationException($"Could not create OpenAPI value for key '{key}' of Smart Enum '{type.FullName}'. The IOpenApiValueFactory returned null.");

                     return new SmartEnumItem(item.Key, item.Item, item.Identifier, value);
                  })
                  .ToList();
   }

   /// <summary>
   /// Determines a value factory and key selector for the given type and key type.
   /// </summary>
   /// <param name="type">Type.</param>
   /// <param name="keyType">The key type.</param>
   /// <exception cref="NotSupportedException">Thrown when the key type is not supported.</exception>
   protected virtual KeyPropertyValueFactory DetermineValueFactoryAndKeySelector(
      Type type,
      Type keyType)
   {
      if (MetadataLookup.Find(type) is not Metadata.Keyed metadata)
         throw new NotSupportedException($"The type '{type.FullName}' is not supported.");

      return DetermineValueFactoryAndKeySelector(metadata);
   }

   private KeyPropertyValueFactory DetermineValueFactoryAndKeySelector(
      Metadata.Keyed metadata)
   {
      if (_valueFactoryProvider.TryGet(metadata.KeyType, out var factory))
         return new(factory, metadata.GetKey);

      if (MetadataLookup.Find(metadata.KeyType) is not Metadata.Keyed keyTypeMetadata)
         throw new NotSupportedException($"The key type '{metadata.KeyType.FullName}' of type '{metadata.Type.FullName}' is not supported.");

      var keyPropertyValueFactory = DetermineValueFactoryAndKeySelector(keyTypeMetadata);

      return keyPropertyValueFactory with { KeySelector = o => keyPropertyValueFactory.KeySelector(metadata.GetKey(o)) };
   }

   /// <summary>
   /// Copies relevant properties from the key type schema to the provided schema.
   /// </summary>
   /// <param name="schema">The target schema to which properties are copied.</param>
   /// <param name="context">The current schema filter context.</param>
   /// <param name="keySchema">The schema of the key type from which properties are copied.</param>
   protected virtual void CopyPropertiesFromKeyTypeSchema(
      OpenApiSchema schema,
      SchemaFilterContext context,
      IOpenApiSchema keySchema)
   {
      schema.Type = keySchema.Type;
      schema.Format = keySchema.Format;
      schema.Minimum = keySchema.Minimum;
      schema.Maximum = keySchema.Maximum;

      // Otherwise the type gets: "additionalProperties": false
      schema.AdditionalPropertiesAllowed = true;
      schema.AdditionalProperties = null;
   }
}
