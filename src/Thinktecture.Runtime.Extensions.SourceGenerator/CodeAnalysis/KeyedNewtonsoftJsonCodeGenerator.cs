using System.Text;

namespace Thinktecture.CodeAnalysis;

public sealed class KeyedNewtonsoftJsonCodeGenerator : CodeGeneratorBase
{
   private readonly KeyedSerializerGeneratorState _state;
   private readonly StringBuilder _sb;

   public override string CodeGeneratorName => "Keyed-NewtonsoftJson-CodeGenerator";
   public override string FileNameSuffix => ".NewtonsoftJson";

   public KeyedNewtonsoftJsonCodeGenerator(KeyedSerializerGeneratorState state, StringBuilder stringBuilder)
   {
      _state = state;
      _sb = stringBuilder;
   }

   public override void Generate(CancellationToken cancellationToken)
   {
      // A ref struct cannot be a generic argument of the generated converter, so a ref-struct factory
      // (for example ReadOnlySpan<char> or ReadOnlySpan<byte>) is ignored and the key type is used instead.
      var customFactory = _state.AttributeInfo
                                .ObjectFactories
                                .FirstOrDefault(f => !f.IsRefLike && f.UseForSerialization.HasSerializationFramework(SerializationFrameworks.NewtonsoftJson));
      var keyType = customFactory?.TypeFullyQualified ?? _state.KeyMember?.TypeFullyQualified;

      if (ReferenceEquals(keyType, null))
         return;

      _sb.Append(GENERATED_CODE_PREFIX).Append(@"
");

      if (!ReferenceEquals(_state.Namespace, null))
      {
         _sb.Append(@"
namespace ").Append(_state.Namespace).Append(@";
");
      }

      _sb.RenderContainingTypesStart(_state.ContainingTypes);

      var hasGenerics = !_state.GenericParameters.IsDefaultOrEmpty || _state.ContainingTypes.Any(ct => !ct.GenericParameters.IsDefaultOrEmpty);

      _sb.Append(@"
[global::Newtonsoft.Json.JsonConverterAttribute(typeof(");

      if (hasGenerics)
      {
         _sb.Append("ValueObjectNewtonsoftJsonConverterFactory");
      }
      else
      {
         _sb.Append("global::Thinktecture.Json.ThinktectureNewtonsoftJsonConverter<").AppendTypeFullyQualified(_state.Type).Append(", ").Append(keyType).Append(", ").AppendTypeFullyQualified(_state.AttributeInfo.ValidationError).Append(">");
      }

      _sb.Append(@"))]
");

      _sb.Append("partial ").AppendTypeKind(_state.Type).Append(" ").Append(_state.Name).AppendGenericTypeParameters(_state).Append(@"
{
}");

      _sb.RenderContainingTypesEnd(_state.ContainingTypes);

      if (hasGenerics)
         GenerateFactory(keyType);

      _sb.Append(@"
");
   }

   private void GenerateFactory(string keyType)
   {
      var keyTypeParamIndex = _state.FindGenericParameterIndex(keyType);

      _sb.Append(@"

").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
[global::System.Diagnostics.DebuggerNonUserCodeAttribute]
file class ValueObjectNewtonsoftJsonConverterFactory : global::Newtonsoft.Json.JsonConverter
{
   private static readonly global::System.Collections.Concurrent.ConcurrentDictionary<global::System.Type, global::Newtonsoft.Json.JsonConverter> _converterByType = new();

   public override bool CanConvert(global::System.Type objectType)
   {
      objectType = global::System.Nullable.GetUnderlyingType(objectType) ?? objectType;
");

      _sb.Append(@"
      if (!objectType.IsGenericType || objectType.IsGenericTypeDefinition)
         return false;

      return typeof(").AppendTypeFullyQualifiedWithoutGenerics(_state, _state.ContainingTypes).AppendGenericTypeParameters(_state, constructOpenGeneric: true).Append(@") == objectType.GetGenericTypeDefinition();");

      _sb.Append(@"
   }

   public override object? ReadJson(global::Newtonsoft.Json.JsonReader reader, global::System.Type objectType, object? existingValue, global::Newtonsoft.Json.JsonSerializer serializer)
   {
      return _converterByType.GetOrAdd(objectType, CreateConverter).ReadJson(reader, objectType, existingValue, serializer);
   }

   public override void WriteJson(global::Newtonsoft.Json.JsonWriter writer, object? value, global::Newtonsoft.Json.JsonSerializer serializer)
   {
      if (global::System.Object.ReferenceEquals(value, null))
      {
         writer.WriteNull();
      }
      else
      {
         _converterByType.GetOrAdd(value.GetType(), CreateConverter).WriteJson(writer, value, serializer);
      }
   }

   private static global::Newtonsoft.Json.JsonConverter CreateConverter(global::System.Type objectType)
   {
      if (global::System.Object.ReferenceEquals(objectType, null))
         throw new global::System.ArgumentNullException(nameof(objectType));

      objectType = global::System.Nullable.GetUnderlyingType(objectType) ?? objectType;

      var converterType = typeof(global::Thinktecture.Json.ThinktectureNewtonsoftJsonConverter<,,>).MakeGenericType(objectType, ");

      if (keyTypeParamIndex is not null)
      {
         _sb.Append("objectType.GetGenericArguments()[").Append(keyTypeParamIndex.Value).Append("]");
      }
      else
      {
         _sb.Append("typeof(").Append(keyType).Append(")");
      }

      _sb.Append(", typeof(").AppendTypeFullyQualified(_state.AttributeInfo.ValidationError).Append(@"));

      return (global::Newtonsoft.Json.JsonConverter?)global::System.Activator.CreateInstance(converterType)
         ?? throw new global::System.Exception($""Could not create an instance of json converter of type \""{converterType.FullName}\""."");
   }
}");
   }
}
