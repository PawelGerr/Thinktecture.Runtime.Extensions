using System.Text;
using Thinktecture.Json;

namespace Thinktecture.CodeAnalysis.ValueObjects;

public sealed class ComplexValueObjectJsonCodeGenerator<T> : CodeGeneratorBase
   where T : ITypeInformation, IHasGenerics
{
   private readonly T _type;
   private readonly ImmutableArray<InstanceMemberInfo> _assignableInstanceFieldsAndProperties;
   private readonly StringBuilder _sb;

   public override string CodeGeneratorName => "Complex-ValueObject-SystemTextJson-CodeGenerator";
   public override string FileNameSuffix => ".Json";

   public ComplexValueObjectJsonCodeGenerator(
      T type,
      ImmutableArray<InstanceMemberInfo> assignableInstanceFieldsAndProperties,
      StringBuilder stringBuilder)
   {
      _type = type;
      _assignableInstanceFieldsAndProperties = assignableInstanceFieldsAndProperties;
      _sb = stringBuilder;
   }

   public override void Generate(CancellationToken cancellationToken)
   {
      _sb.Append(GENERATED_CODE_PREFIX).Append(@"
");

      if (!ReferenceEquals(_type.Namespace, null))
      {
         _sb.Append(@"
namespace ").Append(_type.Namespace).Append(@";
");
      }

      _sb.RenderContainingTypesStart(_type.ContainingTypes)
         .Append(@"
[global::System.Text.Json.Serialization.JsonConverterAttribute(typeof(ValueObjectJsonConverterFactory))]
partial ").AppendTypeKind(_type).Append(" ").Append(_type.Name).AppendGenericTypeParameters(_type).Append(@"
{");

      GenerateConverter(cancellationToken);

      _sb.Append(@"
}");
      _sb.RenderContainingTypesEnd(_type.ContainingTypes);

      GenerateFactory();
   }

   private void GenerateConverter(CancellationToken cancellationToken)
   {
      _sb.Append(@"
   /// <summary>
   /// JSON converter for ").AppendTypeForXmlComment(_type).Append(@".
   /// </summary>
   ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
   [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
   public sealed class ValueObjectJsonConverter : global::System.Text.Json.Serialization.JsonConverter<").AppendTypeFullyQualified(_type).Append(@">
   {");

      for (var i = 0; i < _assignableInstanceFieldsAndProperties.Length; i++)
      {
         var memberInfo = _assignableInstanceFieldsAndProperties[i];

         if (memberInfo.JsonIgnoreCondition != JsonIgnoreCondition.Always
             && memberInfo.SpecialType != SpecialType.System_Object)
         {
            _sb.Append(@"
      private readonly global::System.Text.Json.Serialization.JsonConverter<").AppendTypeFullyQualified(memberInfo).Append("> _").AppendArgumentName(memberInfo.ArgumentName).Append("Converter;");
         }

         _sb.Append(@"
      private readonly string _").AppendArgumentName(memberInfo.ArgumentName).Append("PropertyName;");
      }

      _sb.Append(@"

      /// <summary>
      /// Initializes JSON converter for ").AppendTypeForXmlComment(_type).Append(@".
      /// </summary>
      public ValueObjectJsonConverter(global::System.Text.Json.JsonSerializerOptions options)
      {
         if(global::System.Object.ReferenceEquals(options, null))
            throw new global::System.ArgumentNullException(nameof(options));

         var namingPolicy = options.PropertyNamingPolicy;
");

      cancellationToken.ThrowIfCancellationRequested();

      for (var i = 0; i < _assignableInstanceFieldsAndProperties.Length; i++)
      {
         var memberInfo = _assignableInstanceFieldsAndProperties[i];

         if (memberInfo.JsonIgnoreCondition != JsonIgnoreCondition.Always
             && memberInfo.SpecialType != SpecialType.System_Object)
         {
            _sb.Append(@"
         this._").AppendArgumentName(memberInfo.ArgumentName).Append("Converter = (global::System.Text.Json.Serialization.JsonConverter<").AppendTypeFullyQualified(memberInfo).Append(">)global::Thinktecture.Internal.JsonSerializerOptionsExtensions.GetCustomMemberConverter(options, typeof(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberInfo).Append("));");
         }

         _sb.Append(@"
         this._").AppendArgumentName(memberInfo.ArgumentName).Append("PropertyName = namingPolicy?.ConvertName(\"").Append(memberInfo.Name).Append(@""") ?? """).Append(memberInfo.Name).Append(@""";");
      }

      _sb.Append(@"
      }

      /// <inheritdoc />
      public override ").AppendTypeFullyQualifiedNullAnnotated(_type).Append(@" Read(ref global::System.Text.Json.Utf8JsonReader __reader, global::System.Type __typeToConvert, global::System.Text.Json.JsonSerializerOptions __options)
      {
         if (__reader.TokenType == global::System.Text.Json.JsonTokenType.Null)
            ");

      if (_type.DisallowsDefaultValue)
      {
         _sb.Append("throw new global::System.Text.Json.JsonException($\"Cannot convert null to type \\\"").AppendTypeMinimallyQualified(_type).Append("\\\" because it doesn't allow default values.\");");
      }
      else
      {
         _sb.Append("return default;");
      }

      _sb.Append(@"

         if (__reader.TokenType != global::System.Text.Json.JsonTokenType.StartObject)
            throw new global::System.Text.Json.JsonException($""Unexpected token \""{__reader.TokenType}\"" when trying to deserialize \""").AppendTypeMinimallyQualified(_type).Append(@"\"". Expected token: \""{(global::System.Text.Json.JsonTokenType.StartObject)}\""."");
");

      cancellationToken.ThrowIfCancellationRequested();

      for (var i = 0; i < _assignableInstanceFieldsAndProperties.Length; i++)
      {
         var memberInfo = _assignableInstanceFieldsAndProperties[i];

         // Prepare variables for properties with "JsonIgnoreCondition.Always" as well

         if (!memberInfo.IsReferenceTypeOrNullableStruct && memberInfo.DisallowsDefaultValue)
         {
            _sb.Append(@"
         global::Thinktecture.Argument<").AppendTypeFullyQualified(memberInfo).Append("> ").AppendEscaped(memberInfo.ArgumentName).Append(" = default;");
         }
         else
         {
            _sb.Append(@"
         ").AppendTypeFullyQualifiedNullAnnotated(memberInfo).Append(" ").AppendEscaped(memberInfo.ArgumentName).Append(" = default;");
         }
      }

      // The fixed parameters and locals of this method share their scope with one local per member, named after
      // the member's argument name. They all carry a double-underscore prefix to prevent a collision
      // (CS0128/CS0136, or CS0841 when a member local shadows a parameter that is used before the local's
      // declaration). The prefix is safe by construction: AppendArgumentName strips a leading run of underscores
      // only when the next character is a letter, so a member-derived identifier can never start with "__"
      // followed by a letter. That invariant additionally depends on ArgumentName.RenderAsIs being false, which
      // holds here because InstanceMemberInfo always creates its ArgumentName with the default renderAsIs: false.
      _sb.Append(@"

         var __comparer = __options.PropertyNameCaseInsensitive ? global::System.StringComparer.OrdinalIgnoreCase : global::System.StringComparer.Ordinal;

         while (__reader.Read())
         {
            if (__reader.TokenType == global::System.Text.Json.JsonTokenType.EndObject)
               break;

            if (__reader.TokenType != global::System.Text.Json.JsonTokenType.PropertyName)
               throw new global::System.Text.Json.JsonException($""Unexpected token \""{__reader.TokenType}\"" when trying to deserialize \""").AppendTypeMinimallyQualified(_type).Append(@"\"". Expected token: \""{(global::System.Text.Json.JsonTokenType.PropertyName)}\""."");

            var __propName = __reader.GetString();

            if(!__reader.Read())
               throw new global::System.Text.Json.JsonException($""Unexpected end of the JSON message when trying the read the value of \""{__propName}\"" during deserialization of \""").AppendTypeMinimallyQualified(_type).Append(@"\""."");
");

      cancellationToken.ThrowIfCancellationRequested();

      for (var i = 0; i < _assignableInstanceFieldsAndProperties.Length; i++)
      {
         var memberInfo = _assignableInstanceFieldsAndProperties[i];

         if (i == 0)
         {
            _sb.Append(@"
            if ");
         }
         else
         {
            _sb.Append(@"
            else if ");
         }

         _sb.Append("(__comparer.Equals(__propName, this._").AppendArgumentName(memberInfo.ArgumentName).Append(@"PropertyName))
            {");

         // Although empty, keep the condition; otherwise we end up in "else" and throw an exception
         if (memberInfo.JsonIgnoreCondition != JsonIgnoreCondition.Always)
         {
            _sb.Append(@"
               ").AppendEscaped(memberInfo.ArgumentName).Append(" = ");

            if (memberInfo.SpecialType == SpecialType.System_Object)
            {
               _sb.Append("global::System.Text.Json.JsonSerializer.Deserialize<object>(ref __reader, __options);");
            }
            else
            {
               _sb.Append("this._").AppendArgumentName(memberInfo.ArgumentName).Append("Converter.Read(ref __reader, typeof(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberInfo).Append(@"), __options);");
            }
         }
         else
         {
            // The reader is positioned on the first token of the value. Skip the whole value (including
            // nested objects/arrays) so the loop advances to the next property instead of descending into it.
            _sb.Append(@"
               // ").Append(memberInfo.Name).Append(@" has JsonIgnoreCondition.Always, so we do not deserialize it.
               __reader.Skip();");
         }

         _sb.Append(@"
            }");
      }

      if (_assignableInstanceFieldsAndProperties.Length > 0)
      {
         _sb.Append(@"
            else
            {
               throw new global::System.Text.Json.JsonException($""Unknown member \""{__propName}\"" encountered when trying to deserialize \""").AppendTypeMinimallyQualified(_type).Append(@"\""."");
            }");
      }

      _sb.Append(@"
         }");

      for (var i = 0; i < _assignableInstanceFieldsAndProperties.Length; i++)
      {
         var memberInfo = _assignableInstanceFieldsAndProperties[i];

         if (memberInfo is { IsReferenceTypeOrNullableStruct: false, DisallowsDefaultValue: true })
         {
            _sb.Append(@"

         if (!").AppendEscaped(memberInfo.ArgumentName).Append(@".IsSet)
            throw new global::System.Text.Json.JsonException($""Cannot deserialize type \""").AppendTypeMinimallyQualified(_type).Append("\\\" because the member \\\"").Append(memberInfo.Name).Append("\\\" of type \\\"").AppendTypeFullyQualified(memberInfo).Append("\\\" is missing and does not allow default values.\");");
         }
      }

      _sb.Append(@"

         var __validationError = ").AppendTypeFullyQualified(_type).Append(".Validate(");

      cancellationToken.ThrowIfCancellationRequested();

      for (var i = 0; i < _assignableInstanceFieldsAndProperties.Length; i++)
      {
         var memberInfo = _assignableInstanceFieldsAndProperties[i];

         _sb.Append(@"
                                    ").AppendEscaped(memberInfo.ArgumentName).Append(memberInfo is { IsReferenceTypeOrNullableStruct: false, DisallowsDefaultValue: true } ? ".Value," : "!,");
      }

      _sb.Append(@"
                                    out var __obj);

         if (!global::System.Object.ReferenceEquals(__validationError, null))
            throw new global::System.Text.Json.JsonException(__validationError.ToString() ?? ""Unable to deserialize \""").Append(_type.Name).Append(@"\""."");

         return __obj;
      }

      /// <inheritdoc />
      public override void Write(global::System.Text.Json.Utf8JsonWriter writer, ").AppendTypeFullyQualified(_type).Append(@" value, global::System.Text.Json.JsonSerializerOptions options)
      {
         writer.WriteStartObject();

         var ignoreNullValues = options.DefaultIgnoreCondition is global::System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull or global::System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault;
         var ignoreDefaultValues = options.DefaultIgnoreCondition == global::System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault;
");

      cancellationToken.ThrowIfCancellationRequested();

      for (var i = 0; i < _assignableInstanceFieldsAndProperties.Length; i++)
      {
         var memberInfo = _assignableInstanceFieldsAndProperties[i];

         if (memberInfo.JsonIgnoreCondition == JsonIgnoreCondition.Always)
            continue;

         _sb.Append(@"
         var ").AppendEscaped(memberInfo.ArgumentName).Append("PropertyValue = value.").AppendIdentifier(memberInfo.Name).Append(@";
");

         if (memberInfo.JsonIgnoreCondition != JsonIgnoreCondition.Never)
         {
            if (memberInfo.IsReferenceTypeOrNullableStruct)
            {
               var ignoreNullValuesCondition = memberInfo.JsonIgnoreCondition is JsonIgnoreCondition.WhenWritingNull or JsonIgnoreCondition.WhenWritingDefault
                                                  ? null
                                                  : "!ignoreNullValues || ";

               _sb.Append(@"
         if(").Append(ignoreNullValuesCondition).AppendNullCheckPrefix(memberInfo.IsReferenceType, memberInfo.IsNullableStruct, negate: true).AppendEscaped(memberInfo.ArgumentName).Append("PropertyValue").AppendNullCheckSuffix(memberInfo.IsReferenceType, memberInfo.IsNullableStruct, negate: true).Append(@")
         {");
            }
            else
            {
               var ignoreDefaultValuesCondition = memberInfo.JsonIgnoreCondition is JsonIgnoreCondition.WhenWritingDefault
                                                     ? null
                                                     : "!ignoreDefaultValues || ";
               _sb.Append(@"
         if(").Append(ignoreDefaultValuesCondition).Append("!").AppendEscaped(memberInfo.ArgumentName).Append("PropertyValue.Equals(default(").AppendTypeFullyQualified(memberInfo).Append(@")))
         {");
            }
         }

         _sb.Append(@"
            writer.WritePropertyName(this._").AppendArgumentName(memberInfo.ArgumentName).Append("PropertyName);");

         if (memberInfo.SpecialType == SpecialType.System_Object)
         {
            _sb.Append(@"
            global::System.Text.Json.JsonSerializer.Serialize(writer, ").AppendEscaped(memberInfo.ArgumentName).Append("PropertyValue, options);");
         }
         else
         {
            _sb.Append(@"
            this._").AppendArgumentName(memberInfo.ArgumentName).Append("Converter.Write(writer, ").AppendEscaped(memberInfo.ArgumentName).Append("PropertyValue, options);");
         }

         if (memberInfo.JsonIgnoreCondition != JsonIgnoreCondition.Never)
         {
            _sb.Append(@"
         }");
         }
      }

      _sb.Append(@"
         writer.WriteEndObject();
      }
   }");
   }

   private void GenerateFactory()
   {
      var isGeneric = !_type.GenericParameters.IsDefaultOrEmpty || _type.ContainingTypes.Any(ct => !ct.GenericParameters.IsDefaultOrEmpty);

      _sb.Append(@"

").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
[global::System.Diagnostics.DebuggerNonUserCodeAttribute]
file class ValueObjectJsonConverterFactory : global::System.Text.Json.Serialization.JsonConverterFactory
{
   public override bool CanConvert(global::System.Type typeToConvert)
   {");

      if (isGeneric)
      {
         _sb.Append(@"
      if (!typeToConvert.IsGenericType || typeToConvert.IsGenericTypeDefinition)
         return false;

      return typeof(").AppendTypeFullyQualifiedWithoutGenerics(_type, _type.ContainingTypes).AppendGenericTypeParameters(_type, constructOpenGeneric: true).Append(") == typeToConvert.GetGenericTypeDefinition();");
      }
      else
      {
         _sb.Append(@"
      return typeof(").AppendTypeFullyQualified(_type).Append(") == typeToConvert;");
      }

      _sb.Append(@"
   }

   public override global::System.Text.Json.Serialization.JsonConverter CreateConverter(global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options)
   {
      if (global::System.Object.ReferenceEquals(typeToConvert, null))
         throw new global::System.ArgumentNullException(nameof(typeToConvert));

      if (global::System.Object.ReferenceEquals(options, null))
         throw new global::System.ArgumentNullException(nameof(options));
");

      if (isGeneric)
      {
         _sb.Append(@"
      var converterType = typeToConvert.GetNestedType(""ValueObjectJsonConverter"")
         ?? throw new global::System.Exception(""Implementation of the json converter for the complex value object \""").AppendTypeFullyQualified(_type).Append(@"\"" not found."");

      converterType = converterType.MakeGenericType(typeToConvert.GenericTypeArguments);

      return (global::System.Text.Json.Serialization.JsonConverter?)global::System.Activator.CreateInstance(converterType, options)
         ?? throw new global::System.Exception($""Could not create an instance of json converter of type \""{converterType.FullName}\""."");");
      }
      else
      {
         _sb.Append(@"
      return new ").AppendTypeFullyQualified(_type).Append(".ValueObjectJsonConverter(options);");
      }

      _sb.Append(@"
   }
}
");
   }
}
