using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Thinktecture.Runtime.Tests.Json.ThinktectureNewtonsoftJsonConverterTests.TestClasses;
using Thinktecture.Runtime.Tests.TestEnums;
using Thinktecture.Runtime.Tests.TestRegularUnions;
using Thinktecture.Runtime.Tests.TestValueObjects;
using JsonSerializer = Newtonsoft.Json.JsonSerializer;

namespace Thinktecture.Runtime.Tests.Json.ThinktectureNewtonsoftJsonConverterTests;

public class WriteJson : JsonTestsBase
{
   public static IEnumerable<object[]> DataForValueObjectWithMultipleProperties =>
   [
      [null, "null"],
      [ValueObjectWithMultipleProperties.Create(0, null, null!), "{\"StructProperty\":0.0,\"NullableStructProperty\":null,\"ReferenceProperty\":null}"],
      [ValueObjectWithMultipleProperties.Create(0, null, null!), "{\"StructProperty\":0.0}", null, NullValueHandling.Ignore],
      [ValueObjectWithMultipleProperties.Create(0, 0, String.Empty), "{\"StructProperty\":0.0,\"NullableStructProperty\":0,\"ReferenceProperty\":\"\"}"],
      [ValueObjectWithMultipleProperties.Create(1, 42, "Value"), "{\"StructProperty\":1.0,\"NullableStructProperty\":42,\"ReferenceProperty\":\"Value\"}"],
      [ValueObjectWithMultipleProperties.Create(1, 42, "Value"), "{\"structProperty\":1.0,\"nullableStructProperty\":42,\"referenceProperty\":\"Value\"}", new CamelCaseNamingStrategy()]
   ];

   [Fact]
   public void Should_deserialize_enum_if_null_and_default()
   {
      Serialize<SmartEnum_IntBased, int>(null).Should().Be("null");
      Serialize<SmartEnum_StringBased, string>(null).Should().Be("null");
   }

   [Fact]
   public void Should_deserialize_keyed_value_object_if_null_and_default()
   {
      Serialize<IntBasedReferenceValueObject, int>(null).Should().Be("null");
      Serialize<StringBasedReferenceValueObject, string>(null).Should().Be("null");
      SerializeNullableStruct<IntBasedStructValueObject, int>(null).Should().Be("null");
      SerializeNullableStruct<StringBasedStructValueObject, string>(null).Should().Be("null");
      SerializeStruct<IntBasedStructValueObject, int>(default).Should().Be("0");
   }

   [Fact]
   public void Should_deserialize_value_object_if_null_and_default()
   {
      Serialize<TestValueObject_Complex_Class>(null).Should().Be("null");
      Serialize<TestValueObject_Complex_Struct?>(null).Should().Be("null");
      Serialize<TestValueObject_Complex_Struct>(default).Should().Be("{\"Property1\":null,\"Property2\":null}");
      Serialize<GenericComplexValueObjectStruct<string, int, TimeSpan>?>(null).Should().Be("null");
   }

   [Theory]
   [MemberData(nameof(DataForStringBasedEnumTest))]
   public void Should_serialize_string_based_enum(SmartEnum_StringBased enumValue, string expectedJson)
   {
      var json = Serialize<SmartEnum_StringBased, string>(enumValue);

      json.Should().Be(expectedJson);
   }

   [Theory]
   [MemberData(nameof(DataForIntBasedEnumTest))]
   public void Should_serialize_int_based_enum(SmartEnum_IntBased enumValue, string expectedJson)
   {
      var json = Serialize<SmartEnum_IntBased, int>(enumValue);

      json.Should().Be(expectedJson);
   }

   [Theory]
   [MemberData(nameof(DataForValueObjectWithMultipleProperties))]
   public void Should_serialize_value_type_with_multiple_properties(
      ValueObjectWithMultipleProperties value,
      string expectedJson,
      NamingStrategy namingStrategy = null,
      NullValueHandling nullValueHandling = NullValueHandling.Include)
   {
      var json = Serialize(value, namingStrategy, nullValueHandling);

      json.Should().Be(expectedJson);
   }

   [Fact]
   public void Should_serialize_using_custom_factory_specified_by_ObjectFactoryAttribute()
   {
      var json = Serialize<BoundaryWithFactories, string>(BoundaryWithFactories.Create(1, 2));

      json.Should().Be("\"1:2\"");
   }

   [Fact]
   public void Should_serialize_enum_with_ValidationErrorAttribute()
   {
      var value = Serialize<TestSmartEnum_CustomError, string, CustomValidationError>(TestSmartEnum_CustomError.Item1);

      value.Should().BeEquivalentTo("\"item1\"");
   }

   [Fact]
   public void Should_serialize_simple_value_object_with_ValidationErrorAttribute()
   {
      var value = Serialize<StringBasedReferenceValueObjectWithCustomError, string, StringBasedReferenceValidationError>(StringBasedReferenceValueObjectWithCustomError.Create("value"));

      value.Should().BeEquivalentTo("\"value\"");
   }

   [Fact]
   public void Should_serialize_complex_value_object_with_ValidationErrorAttribute()
   {
      var value = Serialize(BoundaryWithCustomError.Create(1, 2), new CamelCaseNamingStrategy());

      value.Should().BeEquivalentTo("{\"lower\":1.0,\"upper\":2.0}");
   }

   [Fact]
   public void Should_serialize_value_object_with_object_key()
   {
      var obj = ObjectBaseValueObject.Create(new { Test = 1 });
      var value = Serialize<ObjectBaseValueObject, object, ValidationError>(obj);

      value.Should().BeEquivalentTo("{\"Test\":1}");
   }

   [Fact]
   public void Should_serialize_complex_value_object_with_object_property()
   {
      var obj = ComplexValueObjectWithObjectProperty.Create(new { Test = 1 });
      var value = Serialize(obj);

      value.Should().BeEquivalentTo("{\"Property\":{\"Test\":1}}");
   }

   [Theory]
   [InlineData("2025", 2025, null, null)]
   [InlineData("2025-06", 2025, 6, null)]
   [InlineData("2025-06-19", 2025, 6, 19)]
   public void Should_serialize_regular_union_with_factory(string expectedJson, int year, int? month, int? day)
   {
      PartiallyKnownDateSerializable obj = expectedJson.Split('-').Length switch
      {
         1 => new PartiallyKnownDateSerializable.YearOnly(year),
         2 => new PartiallyKnownDateSerializable.YearMonth(year, month!.Value),
         3 => new PartiallyKnownDateSerializable.Date(year, month!.Value, day!.Value),
         _ => throw new Exception("Invalid test data")
      };
      var json = Serialize<PartiallyKnownDateSerializable, string>(obj);
      json.Should().Be($"\"{expectedJson}\"");
   }

   [Fact]
   public void Should_serialize_regular_union_with_factory_null()
   {
      var json = Serialize<PartiallyKnownDateSerializable, string>(null);
      json.Should().Be("null");
   }

   [Fact]
   public void Should_serialize_generic_class()
   {
      var obj = GenericComplexValueObject<string, int, TimeSpan>.Create(
         "text",
         "nullable-text",
         42,
         43,
         TimeSpan.FromSeconds(10),
         TimeSpan.FromSeconds(11)
      );

      var json = Serialize(obj);

      json.Should().Be("{\"ClassProperty\":\"text\",\"NullableClassProperty\":\"nullable-text\",\"StructProperty\":42,\"NullableStructProperty\":43,\"Property\":\"00:00:10\",\"NullableProperty\":\"00:00:11\"}");
   }

   [Fact]
   public void Should_serialize_generic_struct()
   {
      var obj = GenericComplexValueObjectStruct<string, int, TimeSpan>.Create(
         "text",
         "nullable-text",
         42,
         43,
         TimeSpan.FromSeconds(10),
         TimeSpan.FromSeconds(11)
      );

      var json = Serialize(obj);

      json.Should().Be("{\"ClassProperty\":\"text\",\"NullableClassProperty\":\"nullable-text\",\"StructProperty\":42,\"NullableStructProperty\":43,\"Property\":\"00:00:10\",\"NullableProperty\":\"00:00:11\"}");
   }

   [Fact]
   public void Should_serialize_nullable_generic_struct()
   {
      GenericComplexValueObjectStruct<string, int, TimeSpan>? obj = GenericComplexValueObjectStruct<string, int, TimeSpan>.Create(
         "text",
         "nullable-text",
         42,
         43,
         TimeSpan.FromSeconds(10),
         TimeSpan.FromSeconds(11)
      );

      var json = Serialize(obj);

      json.Should().Be("{\"ClassProperty\":\"text\",\"NullableClassProperty\":\"nullable-text\",\"StructProperty\":42,\"NullableStructProperty\":43,\"Property\":\"00:00:10\",\"NullableProperty\":\"00:00:11\"}");
   }

   [Fact]
   public void Should_serialize_int_based_generic_smart_enum_Newtonsoft()
   {
      var json = Serialize<SmartEnum_Generic_IntBased<string>, int>(SmartEnum_Generic_IntBased<string>.Item1);

      json.Should().Be("1");
   }

   [Fact]
   public void Should_serialize_null_int_based_generic_smart_enum_as_null_Newtonsoft()
   {
      var json = Serialize<SmartEnum_Generic_IntBased<string>, int>(null);

      json.Should().Be("null");
   }

   [Fact]
   public void Should_round_trip_all_int_based_generic_smart_enum_items_in_WriteJson_Newtonsoft()
   {
      foreach (var original in SmartEnum_Generic_IntBased<string>.Items)
      {
         var json = Serialize<SmartEnum_Generic_IntBased<string>, int>(original);

         var deserialized = DeserializeEnum<SmartEnum_Generic_IntBased<string>>(json);

         deserialized.Should().BeSameAs(original);
      }
   }

   [Fact]
   public void Should_serialize_int_based_generic_smart_enum_with_different_type_arguments_Newtonsoft()
   {
      var stringItem = SmartEnum_Generic_IntBased<string>.Item1;
      var intItem = SmartEnum_Generic_IntBased<int>.Item1;

      var stringJson = Serialize<SmartEnum_Generic_IntBased<string>, int>(stringItem);
      var intJson = Serialize<SmartEnum_Generic_IntBased<int>, int>(intItem);

      stringJson.Should().Be("1");
      intJson.Should().Be("1");
   }

   [Fact]
   public void Should_serialize_string_based_generic_smart_enum_Newtonsoft()
   {
      var json = Serialize<SmartEnum_Generic_StringBased<int>, string>(SmartEnum_Generic_StringBased<int>.Item1);

      json.Should().Be("\"item1\"");
   }

   [Fact]
   public void Should_serialize_null_string_based_generic_smart_enum_as_null_Newtonsoft()
   {
      var json = Serialize<SmartEnum_Generic_StringBased<int>, string>(null);

      json.Should().Be("null");
   }

   [Fact]
   public void Should_round_trip_all_string_based_generic_smart_enum_items_in_WriteJson_Newtonsoft()
   {
      foreach (var original in SmartEnum_Generic_StringBased<int>.Items)
      {
         var json = Serialize<SmartEnum_Generic_StringBased<int>, string>(original);

         var deserialized = DeserializeEnum<SmartEnum_Generic_StringBased<int>>(json);

         deserialized.Should().BeSameAs(original);
      }
   }

   [Fact]
   public void Should_serialize_string_based_generic_smart_enum_with_different_type_arguments_Newtonsoft()
   {
      var intItem = SmartEnum_Generic_StringBased<int>.Item1;
      var doubleItem = SmartEnum_Generic_StringBased<double>.Item1;

      var intJson = Serialize<SmartEnum_Generic_StringBased<int>, string>(intItem);
      var doubleJson = Serialize<SmartEnum_Generic_StringBased<double>, string>(doubleItem);

      intJson.Should().Be("\"item1\"");
      doubleJson.Should().Be("\"item1\"");
   }

   [Fact]
   public void Should_serialize_keyed_smart_enum_nested_in_generic_class()
   {
      var json = Serialize<SmartEnums_NestedInGenericClass.GenericOuter<int>.KeyedSmartEnum, int>(SmartEnums_NestedInGenericClass.GenericOuter<int>.KeyedSmartEnum.Item);

      json.Should().Be("1");
   }

   [Fact]
   public void Should_serialize_keyed_value_object_nested_in_generic_class()
   {
      var json = Serialize<ValueObjects_NestedInGenericClass.GenericOuter<int>.KeyedValueObject, int>(ValueObjects_NestedInGenericClass.GenericOuter<int>.KeyedValueObject.Create(42));

      json.Should().Be("42");
   }

   [Fact]
   public void Should_serialize_complex_value_object_nested_in_generic_class()
   {
      var json = Serialize(ValueObjects_NestedInGenericClass.GenericOuter<int>.ComplexValueObject.Create(42));

      json.Should().Be("{\"Value\":42}");
   }

   [Fact]
   public void Should_serialize_timespan_reference_value_object()
   {
      var json = Serialize<TimeSpanBasedReferenceValueObject, TimeSpan>(TimeSpanBasedReferenceValueObject.Create(TimeSpan.FromHours(1)));

      json.Should().Be("\"01:00:00\"");
   }

   [Fact]
   public void Should_serialize_timespan_struct_value_object()
   {
      var json = SerializeStruct<TimeSpanBasedStructValueObject, TimeSpan>(TimeSpanBasedStructValueObject.Create(TimeSpan.FromHours(1)));

      json.Should().Be("\"01:00:00\"");
   }

   private static T DeserializeEnum<T>(string json)
   {
      using var reader = new StringReader(json);
      using var jsonReader = new JsonTextReader(reader);

      var serializer = JsonSerializer.CreateDefault();

      return serializer.Deserialize<T>(jsonReader);
   }

   private static string Deserialize<T, TKey>(string json)
      where T : IObjectFactory<T, TKey, ValidationError>, IConvertible<TKey>
   {
      using var reader = new StringReader(json);
      using var jsonReader = new JsonTextReader(reader);

      var serializer = JsonSerializer.CreateDefault();

      return serializer.Deserialize<T>(jsonReader) is { } value
                ? Serialize<T, TKey>(value)
                : "null";
   }

   private static string Serialize<T, TKey>(
      T value,
      NamingStrategy namingStrategy = null,
      NullValueHandling nullValueHandling = NullValueHandling.Include)
      where T : IObjectFactory<T, TKey, ValidationError>, IConvertible<TKey>
   {
      return Serialize<T, TKey, ValidationError>(value, namingStrategy, nullValueHandling);
   }

   private static string Serialize<T, TKey, TValidationError>(
      T value,
      NamingStrategy namingStrategy = null,
      NullValueHandling nullValueHandling = NullValueHandling.Include)
      where T : IObjectFactory<T, TKey, TValidationError>, IConvertible<TKey>
      where TValidationError : class, IValidationError<TValidationError>
   {
      return Serialize(value, namingStrategy, nullValueHandling);
   }

   private static string SerializeNullableStruct<T, TKey>(
      T? value,
      NamingStrategy namingStrategy = null,
      NullValueHandling nullValueHandling = NullValueHandling.Include)
      where T : struct, IObjectFactory<T, TKey, ValidationError>, IConvertible<TKey>
   {
      return Serialize(value, namingStrategy, nullValueHandling);
   }

   private static string SerializeStruct<T, TKey>(
      T value,
      NamingStrategy namingStrategy = null,
      NullValueHandling nullValueHandling = NullValueHandling.Include)
      where T : struct, IObjectFactory<T, TKey, ValidationError>, IConvertible<TKey>
   {
      return Serialize(value, namingStrategy, nullValueHandling);
   }

   private static string Serialize<T>(
      T value,
      NamingStrategy namingStrategy = null,
      NullValueHandling nullValueHandling = NullValueHandling.Include)
   {
      using var writer = new StringWriter();
      using var jsonWriter = new JsonTextWriter(writer);

      var settings = new JsonSerializerSettings
                     {
                        NullValueHandling = nullValueHandling
                     };

      if (!ReferenceEquals(namingStrategy, null))
         settings.ContractResolver = new DefaultContractResolver { NamingStrategy = namingStrategy };

      var serializer = JsonSerializer.CreateDefault(settings);

      serializer.Serialize(jsonWriter, value);

      return writer.GetStringBuilder().ToString();
   }
}
