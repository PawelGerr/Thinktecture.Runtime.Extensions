using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using MessagePack;
using MessagePack.Resolvers;
using Thinktecture.Internal;
using Thinktecture.Runtime.Tests.Formatters.ThinktectureMessagePackFormatterTests.TestClasses;
using Thinktecture.Runtime.Tests.TestEnums;
using Thinktecture.Runtime.Tests.TestRegularUnions;
using Thinktecture.Runtime.Tests.TestValueObjects;

namespace Thinktecture.Runtime.Tests.Formatters.ThinktectureMessagePackFormatterTests;

public partial class RoundTripSerialize
{
   private static readonly MethodInfo _serializeRoundTripMethodInfo = typeof(RoundTripSerialize).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic)
                                                                                                .SingleOrDefault(m => m.Name == nameof(RoundTrip) && m.GetParameters().Length == 1)
                                                                      ?? throw new Exception($"Method '{nameof(RoundTrip)}' not found.");

   private readonly MessagePackSerializerOptions _options;

   public RoundTripSerialize()
   {
      var resolver = CompositeResolver.Create(ThinktectureMessageFormatterResolver.Instance, StandardResolver.Instance);
      _options = MessagePackSerializerOptions.Standard.WithResolver(resolver);
   }

   [Fact]
   public void Should_try_deserialize_enum_when_value_is_null_or_default()
   {
      // class - int
      RoundTrip((object)null, (SmartEnum_IntBased)null);
      FluentActions.Invoking(() => RoundTrip(0, (SmartEnum_IntBased)null))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<ValidationException>().WithMessage("There is no item of type 'SmartEnum_IntBased' with the identifier '0'.");

      // class - string
      RoundTrip((object)null, (SmartEnum_StringBased)null);

      // class - class
      RoundTrip((object)null, (SmartEnum_ClassBased)null);
   }

   [Fact]
   public void Should_try_deserialize_keyed_value_object_when_value_is_null_or_default()
   {
      // class - int
      RoundTrip((object)null, (IntBasedReferenceValueObject)null);

      // class - string
      RoundTrip((object)null, (StringBasedReferenceValueObject)null);

      // class - class
      RoundTrip((object)null, (ClassBasedReferenceValueObject)null);

      // nullable struct - int
      RoundTrip((object)null, (IntBasedStructValueObject?)null);
      RoundTrip(0, (IntBasedStructValueObject?)IntBasedStructValueObject.Create(0));

      // struct - no members
      RoundTrip((object)null, EmptyComplexValueObjectDoesNotAllowDefaultStructs.Create());
      RoundTrip(new GenericClass<object>(null), new GenericClass<EmptyComplexValueObjectDoesNotAllowDefaultStructs>(EmptyComplexValueObjectDoesNotAllowDefaultStructs.Create()));

      // struct - int
      RoundTrip(0, IntBasedStructValueObject.Create(0)); // AllowDefaultStructs = true
      FluentActions.Invoking(() => RoundTrip((object)null, default(IntBasedStructValueObject)))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Unexpected msgpack code 192 (nil) encountered.");

      FluentActions.Invoking(() => RoundTrip(0, IntBasedStructValueObjectDoesNotAllowDefaultStructs.Create(0))); // AllowDefaultStructs = true

      // nullable struct - string
      RoundTrip((object)null, (StringBasedStructValueObject?)null);

      // struct - string
      FluentActions.Invoking(() => RoundTrip((object)null, StringBasedStructValueObject.Create(""))) // AllowDefaultStructs = false
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot convert null to type \"StringBasedStructValueObject\" because it doesn't allow default values.");

      // struct - class
      FluentActions.Invoking(() => RoundTrip((object)null, ReferenceTypeBasedStructValueObjectDoesNotAllowDefaultStructs.Create(new TestClass()))) // AllowDefaultStructs = false
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot convert null to type \"ReferenceTypeBasedStructValueObjectDoesNotAllowDefaultStructs\" because it doesn't allow default values.");
   }

   [Fact]
   public void Should_not_throw_if_AllowDefaultStructs_is_disabled_on_keyed_value_object_and_value_is_default()
   {
      FluentActions.Invoking(() => RoundTrip(new GenericClass<int>(0), new GenericClass<IntBasedStructValueObjectDoesNotAllowDefaultStructs>(IntBasedStructValueObjectDoesNotAllowDefaultStructs.Create(0))))
                   .Should().NotThrow();
   }

   [Fact]
   public void Should_throw_if_AllowDefaultStructs_is_disabled_on_keyed_value_object_and_value_is_null()
   {
      FluentActions.Invoking(() => RoundTrip(new GenericClass<object>(null), (GenericClass<StringBasedStructValueObject>)null))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot convert null to type \"StringBasedStructValueObject\" because it doesn't allow default values.");
   }

   [Fact]
   public void Should_deserialize_value_objects_with_NullInFactoryMethodsYieldsNull()
   {
      RoundTrip((object)null, (StringBasedReferenceValueObjectWithNullInFactoryMethodsYieldsNull)null);

      FluentActions.Invoking(() => RoundTrip("", (StringBasedReferenceValueObjectWithNullInFactoryMethodsYieldsNull)null))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<ValidationException>().WithMessage("Property cannot be empty.");

      FluentActions.Invoking(() => RoundTrip(" ", (StringBasedReferenceValueObjectWithNullInFactoryMethodsYieldsNull)null))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<ValidationException>().WithMessage("Property cannot be empty.");
   }

   [Fact]
   public void Should_deserialize_value_object_if_null_and_default()
   {
      RoundTrip<TestValueObject_Complex_Class_WithFormatter>(null);
      RoundTrip<TestValueObject_Complex_Struct_WithFormatter?>(null);
      RoundTrip<TestValueObject_Complex_Struct_WithFormatter>(default);
   }

   [Fact]
   public void Should_resolve_wrapper_formatter_for_runtime_type_of_derived_smart_enum_item()
   {
      // Regression: FindMetadataForConversion returns the BASE type's metadata for the runtime type of an item of a
      // derived (nested) Smart Enum. The resolver created the formatter for the base type but cast it to
      // IMessagePackFormatter<derived>. Because IMessagePackFormatter<T> is invariant, the cast threw an
      // InvalidCastException inside the static Cache<T> constructor, which the runtime then cached permanently as a
      // TypeInitializationException. The resolver now returns a casting wrapper formatter instead. The wrapper is
      // returned even though the derived type inherits the [MessagePackFormatter] attribute of the base type: the
      // attribute path cannot be honored by MessagePack (its own cast fails), so the skip must be bypassed. Because
      // the default "Instance" has the skip enabled, a non-null result also proves that bypass.
      var runtimeType = SmartEnum_DerivedTypes.ItemOfDerivedType.GetType();
      runtimeType.Should().NotBe(typeof(SmartEnum_DerivedTypes));

      var getFormatter = typeof(ThinktectureMessageFormatterResolver)
                         .GetMethod(nameof(IFormatterResolver.GetFormatter))!
                         .MakeGenericMethod(runtimeType);

      var formatter = getFormatter.Invoke(ThinktectureMessageFormatterResolver.Instance, null);

      formatter.Should().NotBeNull();
   }

   [Fact]
   public void Should_roundtrip_serialize_item_of_derived_smart_enum_type_by_runtime_type()
   {
      // Regression: this is the original crash repro. The non-generic overload makes MessagePack resolve the formatter
      // for the runtime (derived) type. Before the fix our resolver returned null, so MessagePack continued with its
      // AttributeFormatterResolver, which honors the [MessagePackFormatter] attribute the derived type inherits from
      // the base type. That resolver instantiates the BASE type's formatter and casts it to
      // IMessagePackFormatter<derived>. Because IMessagePackFormatter<T> is invariant, the cast threw an
      // InvalidCastException, which the runtime cached permanently as a TypeInitializationException.
      var item = SmartEnum_DerivedTypes.ItemOfDerivedType;
      var runtimeType = item.GetType();
      runtimeType.Should().NotBe(typeof(SmartEnum_DerivedTypes));

      var bytes = MessagePackSerializer.Serialize(runtimeType, item, _options, TestContext.Current.CancellationToken);

      // The derived item is serialized as the key of the base type, exactly like an item of the base type itself.
      MessagePackSerializer.Deserialize<int>(bytes, _options, TestContext.Current.CancellationToken).Should().Be(2);

      var deserializedAsBaseType = MessagePackSerializer.Deserialize<SmartEnum_DerivedTypes>(bytes, _options, TestContext.Current.CancellationToken);
      deserializedAsBaseType.Should().BeSameAs(item);

      // Deserializing via the runtime type exercises the downcast of the wrapper formatter.
      var deserializedAsRuntimeType = MessagePackSerializer.Deserialize(runtimeType, bytes, _options, TestContext.Current.CancellationToken);
      deserializedAsRuntimeType.Should().BeSameAs(item);
   }

   [Fact]
   public void Should_use_directly_applied_formatter_when_derived_smart_enum_item_declares_own_formatter()
   {
      // Regression guard: the casting wrapper formatter for derived runtime types must not shadow a
      // [MessagePackFormatter] attribute the user applied DIRECTLY to the derived type. MessagePack's
      // AttributeFormatterResolver can honor such an attribute, so the resolver defers to it.
      var item = IntBasedEnumWithFormatterOnDerivedType.ItemOfDerivedType;
      var runtimeType = item.GetType();
      runtimeType.Should().NotBe(typeof(IntBasedEnumWithFormatterOnDerivedType));

      var bytes = MessagePackSerializer.Serialize(runtimeType, item, _options, TestContext.Current.CancellationToken);

      // The offset in the payload proves that the formatter declared on the derived type ran, not the wrapper.
      MessagePackSerializer.Deserialize<int>(bytes, _options, TestContext.Current.CancellationToken)
                           .Should().Be(2 + IntBasedEnumWithFormatterOnDerivedType.DerivedItemKeyOffset);

      var deserialized = MessagePackSerializer.Deserialize(runtimeType, bytes, _options, TestContext.Current.CancellationToken);
      deserialized.Should().BeSameAs(item);
   }

   [Fact]
   public void Should_resolve_no_formatter_for_derived_item_with_own_formatter_when_skip_is_enabled()
   {
      var runtimeType = IntBasedEnumWithFormatterOnDerivedType.ItemOfDerivedType.GetType();
      runtimeType.Should().NotBe(typeof(IntBasedEnumWithFormatterOnDerivedType));

      var getFormatter = typeof(ThinktectureMessageFormatterResolver)
                         .GetMethod(nameof(IFormatterResolver.GetFormatter))!
                         .MakeGenericMethod(runtimeType);

      // The default instance has the skip enabled, so the resolver defers to MessagePack's attribute resolution.
      getFormatter.Invoke(ThinktectureMessageFormatterResolver.Instance, null).Should().BeNull();

      // With the skip disabled the wrapper formatter is still built and served, just like for base types with an
      // attribute.
      getFormatter.Invoke(new ThinktectureMessageFormatterResolver(false), null).Should().NotBeNull();
   }

   [Fact]
   public void Should_serialize_item_of_derived_type_with_own_formatter_as_key_when_requested_as_base_type()
   {
      // Resolution by the STATIC type is unaffected: the base type's key-based formatter writes the plain key.
      var bytes = MessagePackSerializer.Serialize(IntBasedEnumWithFormatterOnDerivedType.ItemOfDerivedType, _options, TestContext.Current.CancellationToken);

      MessagePackSerializer.Deserialize<int>(bytes, _options, TestContext.Current.CancellationToken).Should().Be(2);

      var deserialized = MessagePackSerializer.Deserialize<IntBasedEnumWithFormatterOnDerivedType>(bytes, _options, TestContext.Current.CancellationToken);
      deserialized.Should().BeSameAs(IntBasedEnumWithFormatterOnDerivedType.ItemOfDerivedType);
   }

   [Fact]
   public void Should_return_null_formatter_for_type_whose_only_object_factory_has_a_ref_struct_value_type()
   {
      // Regression: the object-factory filter of the resolver excluded only ReadOnlySpan<char>, so a factory with any
      // other ref struct value type passed it. The static Cache<T> constructor then called MakeGenericType with
      // ReadOnlySpan<byte>, which throws an ArgumentException because a ref struct cannot be a generic type argument;
      // the runtime cached that failure as a permanent TypeInitializationException. Every ref-struct factory must be
      // ignored instead, and because this type has no key-based metadata, no formatter remains for it.
      var type = typeof(ClassWithByteSpanObjectFactoryMetadata);

      // Guard: the hand-written explicit interface member must really be discoverable, otherwise the assertion below
      // would hold even without the ref-struct exclusion (see the comment on ClassWithByteSpanObjectFactoryMetadata).
      MetadataLookup.FindMetadataForConversion(type, _ => true, _ => true).Should().NotBeNull();

      var getFormatter = typeof(ThinktectureMessageFormatterResolver)
                         .GetMethod(nameof(IFormatterResolver.GetFormatter))!
                         .MakeGenericMethod(type);

      var formatter = getFormatter.Invoke(ThinktectureMessageFormatterResolver.Instance, null);

      formatter.Should().BeNull();
   }

   [Fact]
   public void Should_roundtrip_serialize_string_based_enum_having_formatter()
   {
      var bytes = MessagePackSerializer.Serialize(StringBasedEnumWithFormatter.ValueA, StandardResolver.Options, TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize<StringBasedEnumWithFormatter>(bytes, StandardResolver.Options, TestContext.Current.CancellationToken);

      value.Should().Be(StringBasedEnumWithFormatter.ValueA);
   }

   [Fact]
   public void Should_roundtrip_serialize_int_based_enum_having_formatter()
   {
      var bytes = MessagePackSerializer.Serialize(IntBasedEnumWithFormatter.Value1, StandardResolver.Options, TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize<IntBasedEnumWithFormatter>(bytes, StandardResolver.Options, TestContext.Current.CancellationToken);

      value.Should().Be(IntBasedEnumWithFormatter.Value1);
   }

   [Theory]
   [InlineData(2025, null, null)]
   [InlineData(2025, 6, null)]
   [InlineData(2025, 6, 19)]
   public void Should_roundtrip_regular_union_with_factory(int year, int? month, int? day)
   {
      var obj = (year, month, day) switch
      {
         (_, { }, { }) => new PartiallyKnownDateSerializable.Date(year, month!.Value, day!.Value),
         (_, { }, null) => new PartiallyKnownDateSerializable.YearMonth(year, month!.Value),
         (_, null, null) => (PartiallyKnownDateSerializable)new PartiallyKnownDateSerializable.YearOnly(year),
         _ => throw new Exception("Invalid test data")
      };

      RoundTrip(obj);
   }

   public static IEnumerable<object[]> DataForValueObject =>
   [
      [new ClassWithIntBasedEnum(SmartEnum_IntBased.Item1)],
      [new ClassWithStringBasedEnum(SmartEnum_StringBased.Item1)],
      [SmartEnum_StringBased.Item1],
      [SmartEnum_IntBased.Item1]
   ];

   [Theory]
   [MemberData(nameof(DataForValueObject))]
   public void Should_roundtrip_serialize(object value)
   {
      _serializeRoundTripMethodInfo.MakeGenericMethod(value.GetType()).Invoke(this, [value]);
   }

   [Fact]
   public void Should_roundtrip_serialize_value_object_with_object_key()
   {
      var obj = ObjectBaseValueObject.Create(new { Test = 1 });

      RoundTrip(obj, o =>
      {
         o.Value.Should().BeOfType<Dictionary<object, object>>()
          .Subject.Should().Contain("Test", (byte)1);
      });
   }

   [Fact]
   public void Should_serialize_complex_value_object_with_object_property()
   {
      var obj = ComplexValueObjectWithObjectProperty.Create(new { Test = 1 });

      RoundTrip(obj, o =>
      {
         o.Property.Should().BeOfType<Dictionary<object, object>>()
          .Subject.Should().Contain("Test", (byte)1);
      });
   }

#if NET9_0_OR_GREATER
   [Fact]
   public void Should_fall_back_to_key_based_conversion_for_span_object_factory_flagged_for_messagepack()
   {
      // Regression: a ReadOnlySpan<char> object factory flagged for MessagePack must be ignored by the resolver,
      // which must fall back to the string key. Before the fix, the static Cache<T> constructor built the formatter
      // with ReadOnlySpan<char> as the generic key argument, throwing inside the static constructor (a ref struct
      // cannot be a generic type argument); the CLR then cached that failure as a permanent TypeInitializationException.
      var original = StringValueObjectWithSpanFactoryForMessagePack.Create("test-value");

      var bytes = MessagePackSerializer.Serialize(original, _options, TestContext.Current.CancellationToken);
      var deserialized = MessagePackSerializer.Deserialize<StringValueObjectWithSpanFactoryForMessagePack>(bytes, _options, TestContext.Current.CancellationToken);

      deserialized.Should().Be(original);
   }
#endif

   private void RoundTrip<T>(
      T value)
   {
      RoundTrip(value, null);
   }

   private void RoundTrip<T>(
      T value,
      Action<T> assert)
   {
      var bytes = MessagePackSerializer.Serialize(value, _options, TestContext.Current.CancellationToken);
      var deserializedValue = MessagePackSerializer.Deserialize<T>(bytes, _options, TestContext.Current.CancellationToken);

      if (!ReferenceEquals(assert, null))
      {
         assert(deserializedValue);
      }
      else
      {
         deserializedValue.Should().Be(value);
      }
   }

   private void RoundTrip<TIn, TOut>(
      TIn serialize,
      TOut expected,
      Action<TOut> assert = null)
   {
      var bytes = MessagePackSerializer.Serialize(serialize, _options, TestContext.Current.CancellationToken);
      var deserializedValue = MessagePackSerializer.Deserialize<TOut>(bytes, _options, TestContext.Current.CancellationToken);

      if (!ReferenceEquals(assert, null))
      {
         assert(deserializedValue);
      }
      else
      {
         deserializedValue.Should().Be(expected);
      }
   }

   public static IEnumerable<object[]> DataForValueObjectWithMultipleProperties =>
   [
      [null],
      [ValueObjectWithMultipleProperties.Create(0, null, null!)],
      [ValueObjectWithMultipleProperties.Create(0, null, null!)],
      [ValueObjectWithMultipleProperties.Create(0, 0, String.Empty)],
      [ValueObjectWithMultipleProperties.Create(1, 42, "Value")],
      [ValueObjectWithMultipleProperties.Create(1, 42, "Value")],
      [ValueObjectWithMultipleProperties.Create(1, 42, "Value")]
   ];

   [Theory]
   [MemberData(nameof(DataForValueObjectWithMultipleProperties))]
   public void Should_roundtrip_serialize_ValueObjectWithMultipleProperties(ValueObjectWithMultipleProperties expectedValueObject)
   {
      var bytes = MessagePackSerializer.Serialize(expectedValueObject, cancellationToken: TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize<ValueObjectWithMultipleProperties>(bytes, cancellationToken: TestContext.Current.CancellationToken);

      value.Should().BeEquivalentTo(expectedValueObject);
   }

   [Theory]
   [InlineData(false)]
   [InlineData(true)]
   public void Should_roundtrip_serialize_using_factory_specified_by_ObjectFactoryAttribute(bool withCustomResolver)
   {
      var options = withCustomResolver ? _options : StandardResolver.Options;

      var bytes = MessagePackSerializer.Serialize(BoundaryWithFactories.Create(1, 2), options, TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize<BoundaryWithFactories>(bytes, options, TestContext.Current.CancellationToken);

      value.Should().BeEquivalentTo(BoundaryWithFactories.Create(1, 2));
   }

   [Fact]
   public void Should_roundtrip_serialize_enum_with_ValidationErrorAttribute()
   {
      var options = StandardResolver.Options;

      var bytes = MessagePackSerializer.Serialize(TestSmartEnum_CustomError.Item1, options, TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize<TestSmartEnum_CustomError>(bytes, options, TestContext.Current.CancellationToken);

      value.Should().BeEquivalentTo(TestSmartEnum_CustomError.Item1);
   }

   [Fact]
   public void Should_deserialize_simple_value_object_with_ValidationErrorAttribute()
   {
      var options = StandardResolver.Options;

      var bytes = MessagePackSerializer.Serialize(StringBasedReferenceValueObjectWithCustomError.Create("value"), options, TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize<StringBasedReferenceValueObjectWithCustomError>(bytes, options, TestContext.Current.CancellationToken);

      value.Should().BeEquivalentTo(StringBasedReferenceValueObjectWithCustomError.Create("value"));
   }

   [Fact]
   public void Should_deserialize_complex_value_object_with_ValidationErrorAttribute()
   {
      var options = StandardResolver.Options;

      var bytes = MessagePackSerializer.Serialize(BoundaryWithCustomError.Create(1, 2), options, TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize<BoundaryWithCustomError>(bytes, options, TestContext.Current.CancellationToken);

      value.Should().BeEquivalentTo(BoundaryWithCustomError.Create(1, 2));
   }

   [Fact]
   public void Should_deserialize_keyed_value_object_having_custom_factory()
   {
      var options = StandardResolver.Options;

      var bytes = MessagePackSerializer.Serialize(IntBasedReferenceValueObjectWithCustomFactoryNames.Get(1), options, TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize<IntBasedReferenceValueObjectWithCustomFactoryNames>(bytes, options, TestContext.Current.CancellationToken);

      value.Should().BeEquivalentTo(IntBasedReferenceValueObjectWithCustomFactoryNames.Get(1));
   }

   [Fact]
   public void Should_deserialize_complex_value_object_having_custom_factory()
   {
      var options = StandardResolver.Options;

      var bytes = MessagePackSerializer.Serialize(BoundaryWithCustomFactoryNames.Get(1, 2), options, TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize<BoundaryWithCustomFactoryNames>(bytes, options, TestContext.Current.CancellationToken);

      value.Should().BeEquivalentTo(BoundaryWithCustomFactoryNames.Get(1, 2));
   }

   [Fact]
   public void Should_deserialize_complex_value_object_having_keys()
   {
      RoundTrip(ComplexValueObjectWithTwoPropertiesAndKeys.Create(1, "Test"));
      RoundTrip(ComplexValueObjectWith3PropertiesAndKeys.Create(1, "Test", 2));
      RoundTrip(ComplexValueObjectWith3PropertiesAndKeys.Create(1, "Test", 2), ComplexValueObjectWithTwoPropertiesAndKeys.Create(1, "Test"));
      RoundTrip(ComplexValueObjectWithKeysAndGaps.Create(1, "Test", 2));
      RoundTrip(ComplexValueObjectWithPartialKeys.Create(1, "Test", 2, true));
   }

   public static IEnumerable<object[]> ObjectWithStructTestData =
   [
      [new GenericClass<IntBasedStructValueObject>(IntBasedStructValueObject.Create(42))],
      [new GenericClass<IntBasedStructValueObject?>(IntBasedStructValueObject.Create(42))],
      [new GenericClass<IntBasedReferenceValueObject>(IntBasedReferenceValueObject.Create(42))],
      [new GenericStruct<IntBasedStructValueObject>(IntBasedStructValueObject.Create(42))],
      [new GenericStruct<IntBasedStructValueObject?>(IntBasedStructValueObject.Create(42))],
      [new GenericStruct<IntBasedReferenceValueObject>(IntBasedReferenceValueObject.Create(42))],
   ];

   [Theory]
   [MemberData(nameof(ObjectWithStructTestData))]
   public void Should_roundtrip_serialize_types_with_struct_properties_using_resolver(object obj)
   {
      Roundtrip_serialize_types_with_struct_properties_using_resolver(true, obj);
      Roundtrip_serialize_types_with_struct_properties_using_resolver(false, obj);
   }

   [Fact]
   public void Should_deserialize_empty_complex_value_object()
   {
      RoundTrip(new TestClass(), EmptyComplexValueObjectDoesNotAllowDefaultStructs.Create());
   }

   [Fact]
   public void Should_throw_if_AllowDefaultStructs_is_disabled_on_complex_value_object_and_value_is_null()
   {
      // null as root
      FluentActions.Invoking(() => RoundTrip((object)null, ComplexValueObjectDoesNotAllowDefaultStructsWithInt.Create(0)))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot convert null to type \"ComplexValueObjectDoesNotAllowDefaultStructsWithInt\" because it doesn't allow default values.");

      FluentActions.Invoking(() => RoundTrip((object)null, ComplexValueObjectDoesNotAllowDefaultStructsWithIntBasedStruct.Create(IntBasedStructValueObjectDoesNotAllowDefaultStructs.Create(0))))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot convert null to type \"ComplexValueObjectDoesNotAllowDefaultStructsWithIntBasedStruct\" because it doesn't allow default values.");

      FluentActions.Invoking(() => RoundTrip((object)null, ComplexValueObjectDoesNotAllowDefaultStructsWithStringBasedStruct.Create(StringBasedStructValueObject.Create(""))))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot convert null to type \"ComplexValueObjectDoesNotAllowDefaultStructsWithStringBasedStruct\" because it doesn't allow default values.");

      // null as property
      FluentActions.Invoking(() => RoundTrip(new GenericClass<object>(null), (GenericClass<ComplexValueObjectDoesNotAllowDefaultStructsWithInt>)null))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot convert null to type \"ComplexValueObjectDoesNotAllowDefaultStructsWithInt\" because it doesn't allow default values.");

      FluentActions.Invoking(() => RoundTrip(new GenericClass<object>(null), (GenericClass<ComplexValueObjectDoesNotAllowDefaultStructsWithIntBasedStruct>)null))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot convert null to type \"ComplexValueObjectDoesNotAllowDefaultStructsWithIntBasedStruct\" because it doesn't allow default values.");

      FluentActions.Invoking(() => RoundTrip(new GenericClass<object>(null), (GenericClass<ComplexValueObjectDoesNotAllowDefaultStructsWithStringBasedStruct>)null))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot convert null to type \"ComplexValueObjectDoesNotAllowDefaultStructsWithStringBasedStruct\" because it doesn't allow default values.");

      // Impossible to handle missing properties if the parent type is not a complex value object but a POCO
   }

   [Fact]
   public void Should_not_throw_if_complex_value_object_property_has_AllowDefaultStructs_equals_to_false_and_value_is_default()
   {
      // property is null or default
      FluentActions.Invoking(() => RoundTrip(new GenericClass<int>(0), ComplexValueObjectDoesNotAllowDefaultStructsWithInt.Create(0)))
                   .Should().NotThrow();

      FluentActions.Invoking(() => RoundTrip(new GenericClass<int>(0), ComplexValueObjectDoesNotAllowDefaultStructsWithIntBasedStruct.Create(IntBasedStructValueObjectDoesNotAllowDefaultStructs.Create(0))))
                   .Should().NotThrow();
   }

   [Fact]
   public void Should_throw_if_complex_value_object_property_has_AllowDefaultStructs_equals_to_false_and_value_is_null_or_default()
   {
      // property is null
      FluentActions.Invoking(() => RoundTrip(new GenericClass<object>(null), ComplexValueObjectDoesNotAllowDefaultStructsWithStringBasedStruct.Create(StringBasedStructValueObject.Create(""))))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot convert null to type \"StringBasedStructValueObject\" because it doesn't allow default values.");

      // missing property
      FluentActions.Invoking(() => RoundTrip(new TestClass(), ComplexValueObjectDoesNotAllowDefaultStructsWithInt.Create(0)))
                   .Should().NotThrow();

      FluentActions.Invoking(() => RoundTrip(new TestClass(), ComplexValueObjectDoesNotAllowDefaultStructsWithIntBasedStruct.Create(IntBasedStructValueObjectDoesNotAllowDefaultStructs.Create(0))))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot deserialize type \"ComplexValueObjectDoesNotAllowDefaultStructsWithIntBasedStruct\" because the member \"Property\" of type \"global::Thinktecture.Runtime.Tests.TestValueObjects.IntBasedStructValueObjectDoesNotAllowDefaultStructs\" is missing and does not allow default values.");

      FluentActions.Invoking(() => RoundTrip(new TestClass(), ComplexValueObjectDoesNotAllowDefaultStructsWithStringBasedStruct.Create(StringBasedStructValueObject.Create(""))))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Cannot deserialize type \"ComplexValueObjectDoesNotAllowDefaultStructsWithStringBasedStruct\" because the member \"Property\" of type \"global::Thinktecture.Runtime.Tests.TestValueObjects.StringBasedStructValueObject\" is missing and does not allow default values.");
   }

   [Fact]
   public void Should_throw_if_complex_value_object_property_has_AllowDefaultStructs_but_the_property_non_nullable()
   {
      FluentActions.Invoking(() => RoundTrip(new GenericClass<object>(null), ComplexValueObjectWithNonNullProperty.Create("")))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("The member \"Property\" of type \"ComplexValueObjectWithNonNullProperty\" must not be null.");

      FluentActions.Invoking(() => RoundTrip(new GenericClass<object>(null), ComplexValueObjectWithPropertyWithoutNullableAnnotation.Create(null!)))
                   .Should().NotThrow();
   }

   [Fact]
   public void Should_roundtrip_serialize_timespan_reference_value_object()
   {
      var timeSpan = TimeSpan.FromHours(1.5);
      var obj = TimeSpanBasedReferenceValueObject.Create(timeSpan);

      RoundTrip(obj);
   }

   [Fact]
   public void Should_roundtrip_serialize_timespan_struct_value_object()
   {
      var timeSpan = TimeSpan.FromHours(1.5);
      var obj = TimeSpanBasedStructValueObject.Create(timeSpan);

      RoundTrip(obj);
   }

   [Fact]
   public void Should_roundtrip_serialize_nullable_timespan_struct_value_object()
   {
      TimeSpanBasedStructValueObject? obj = TimeSpanBasedStructValueObject.Create(TimeSpan.FromMinutes(30));

      RoundTrip(obj);
   }

   [Fact]
   public void Should_try_deserialize_timespan_struct_when_null()
   {
      // nullable struct - null round-trips to null
      RoundTrip((object)null, (TimeSpanBasedStructValueObject?)null);

      // non-nullable struct - null should throw because AllowDefaultStructs = true still can't deserialize null
      FluentActions.Invoking(() => RoundTrip((object)null, default(TimeSpanBasedStructValueObject)))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<MessagePackSerializationException>().WithMessage("Unexpected msgpack code 192 (nil) encountered.");
   }

   [Fact]
   public void Should_roundtrip_serialize_generic_complex_value_object()
   {
      var obj = GenericComplexValueObject<string, int, TimeSpan>.Create(
         "text",
         "nullable-text",
         42,
         43,
         TimeSpan.FromSeconds(10),
         TimeSpan.FromSeconds(11)
      );
      RoundTrip(obj);
   }

   [Fact]
   public void Should_roundtrip_serialize_generic_complex_value_object_struct()
   {
      var obj = GenericComplexValueObjectStruct<string, int, TimeSpan>.Create(
         "text",
         "nullable-text",
         42,
         43,
         TimeSpan.FromSeconds(10),
         TimeSpan.FromSeconds(11)
      );
      RoundTrip(obj);
   }

   [Fact]
   public void Should_roundtrip_serialize_nullable_generic_complex_value_object_struct()
   {
      GenericComplexValueObjectStruct<string, int, TimeSpan>? obj = GenericComplexValueObjectStruct<string, int, TimeSpan>.Create(
         "text",
         "nullable-text",
         42,
         43,
         TimeSpan.FromSeconds(10),
         TimeSpan.FromSeconds(11)
      );
      RoundTrip(obj);
   }

   [Theory]
   [InlineData(1, nameof(SmartEnum_Generic_IntBased<string>.Item1))]
   [InlineData(2, nameof(SmartEnum_Generic_IntBased<string>.Item2))]
   [InlineData(3, nameof(SmartEnum_Generic_IntBased<string>.Item3))]
   public void Should_roundtrip_serialize_int_based_generic_smart_enum(int key, string itemName)
   {
      var item = itemName switch
      {
         nameof(SmartEnum_Generic_IntBased<string>.Item1) => SmartEnum_Generic_IntBased<string>.Item1,
         nameof(SmartEnum_Generic_IntBased<string>.Item2) => SmartEnum_Generic_IntBased<string>.Item2,
         nameof(SmartEnum_Generic_IntBased<string>.Item3) => SmartEnum_Generic_IntBased<string>.Item3,
         _ => throw new ArgumentException("Invalid item name", nameof(itemName))
      };

      var bytes = MessagePackSerializer.Serialize(item, cancellationToken: TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize<int>(bytes, cancellationToken: TestContext.Current.CancellationToken);

      value.Should().Be(key);

      var deserialized = MessagePackSerializer.Deserialize<SmartEnum_Generic_IntBased<string>>(bytes, cancellationToken: TestContext.Current.CancellationToken);
      deserialized.Should().BeSameAs(item);
   }

   [Fact]
   public void Should_serialize_null_to_nil_for_int_based_generic_smart_enum()
   {
      SmartEnum_Generic_IntBased<string> item = null;

      // ReSharper disable once ExpressionIsAlwaysNull
      var bytes = MessagePackSerializer.Serialize(item, cancellationToken: TestContext.Current.CancellationToken);
      var deserialized = MessagePackSerializer.Deserialize<SmartEnum_Generic_IntBased<string>>(bytes, cancellationToken: TestContext.Current.CancellationToken);

      deserialized.Should().BeNull();
   }

   [Fact]
   public void Should_throw_on_invalid_key_for_int_based_generic_smart_enum()
   {
      var bytes = MessagePackSerializer.Serialize(999, cancellationToken: TestContext.Current.CancellationToken);

      FluentActions.Invoking(() => MessagePackSerializer.Deserialize<SmartEnum_Generic_IntBased<string>>(bytes))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<ValidationException>()
                   .WithMessage("*SmartEnum_Generic_IntBased*999*");
   }

   [Fact]
   public void Should_round_trip_all_int_based_generic_smart_enum_items()
   {
      foreach (var original in SmartEnum_Generic_IntBased<string>.Items)
      {
         var bytes = MessagePackSerializer.Serialize(original, cancellationToken: TestContext.Current.CancellationToken);
         var deserialized = MessagePackSerializer.Deserialize<SmartEnum_Generic_IntBased<string>>(bytes, cancellationToken: TestContext.Current.CancellationToken);

         deserialized.Should().BeSameAs(original);
      }
   }

   [Fact]
   public void Should_work_with_different_type_arguments_for_int_based_generic_smart_enum()
   {
      var stringItem = SmartEnum_Generic_IntBased<string>.Item1;
      var intItem = SmartEnum_Generic_IntBased<int>.Item1;

      var stringBytes = MessagePackSerializer.Serialize(stringItem, cancellationToken: TestContext.Current.CancellationToken);
      var intBytes = MessagePackSerializer.Serialize(intItem, cancellationToken: TestContext.Current.CancellationToken);

      var stringDeserialized = MessagePackSerializer.Deserialize<SmartEnum_Generic_IntBased<string>>(stringBytes, cancellationToken: TestContext.Current.CancellationToken);
      var intDeserialized = MessagePackSerializer.Deserialize<SmartEnum_Generic_IntBased<int>>(intBytes, cancellationToken: TestContext.Current.CancellationToken);

      stringDeserialized.Should().BeSameAs(stringItem);
      intDeserialized.Should().BeSameAs(intItem);
   }

   [Theory]
   [InlineData("item1", nameof(SmartEnum_Generic_StringBased<int>.Item1))]
   [InlineData("item2", nameof(SmartEnum_Generic_StringBased<int>.Item2))]
   public void Should_roundtrip_serialize_string_based_generic_smart_enum(string key, string itemName)
   {
      var item = itemName switch
      {
         nameof(SmartEnum_Generic_StringBased<int>.Item1) => SmartEnum_Generic_StringBased<int>.Item1,
         nameof(SmartEnum_Generic_StringBased<int>.Item2) => SmartEnum_Generic_StringBased<int>.Item2,
         _ => throw new ArgumentException("Invalid item name", nameof(itemName))
      };

      var bytes = MessagePackSerializer.Serialize(item, cancellationToken: TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize<string>(bytes, cancellationToken: TestContext.Current.CancellationToken);

      value.Should().Be(key);

      var deserialized = MessagePackSerializer.Deserialize<SmartEnum_Generic_StringBased<int>>(bytes, cancellationToken: TestContext.Current.CancellationToken);
      deserialized.Should().BeSameAs(item);
   }

   [Fact]
   public void Should_serialize_null_to_nil_for_string_based_generic_smart_enum()
   {
      SmartEnum_Generic_StringBased<int> item = null;

      // ReSharper disable once ExpressionIsAlwaysNull
      var bytes = MessagePackSerializer.Serialize(item, cancellationToken: TestContext.Current.CancellationToken);
      var deserialized = MessagePackSerializer.Deserialize<SmartEnum_Generic_StringBased<int>>(bytes, cancellationToken: TestContext.Current.CancellationToken);

      deserialized.Should().BeNull();
   }

   [Fact]
   public void Should_throw_on_invalid_key_for_string_based_generic_smart_enum()
   {
      var bytes = MessagePackSerializer.Serialize("invalid", cancellationToken: TestContext.Current.CancellationToken);

      FluentActions.Invoking(() => MessagePackSerializer.Deserialize<SmartEnum_Generic_StringBased<int>>(bytes))
                   .Should().Throw<MessagePackSerializationException>()
                   .WithInnerException<ValidationException>()
                   .WithMessage("*SmartEnum_Generic_StringBased*invalid*");
   }

   [Fact]
   public void Should_round_trip_all_string_based_generic_smart_enum_items()
   {
      foreach (var original in SmartEnum_Generic_StringBased<int>.Items)
      {
         var bytes = MessagePackSerializer.Serialize(original, cancellationToken: TestContext.Current.CancellationToken);
         var deserialized = MessagePackSerializer.Deserialize<SmartEnum_Generic_StringBased<int>>(bytes, cancellationToken: TestContext.Current.CancellationToken);

         deserialized.Should().BeSameAs(original);
      }
   }

   [Fact]
   public void Should_work_with_different_type_arguments_for_string_based_generic_smart_enum()
   {
      var intItem = SmartEnum_Generic_StringBased<int>.Item1;
      var doubleItem = SmartEnum_Generic_StringBased<double>.Item1;

      var intBytes = MessagePackSerializer.Serialize(intItem, cancellationToken: TestContext.Current.CancellationToken);
      var doubleBytes = MessagePackSerializer.Serialize(doubleItem, cancellationToken: TestContext.Current.CancellationToken);

      var intDeserialized = MessagePackSerializer.Deserialize<SmartEnum_Generic_StringBased<int>>(intBytes, cancellationToken: TestContext.Current.CancellationToken);
      var doubleDeserialized = MessagePackSerializer.Deserialize<SmartEnum_Generic_StringBased<double>>(doubleBytes, cancellationToken: TestContext.Current.CancellationToken);

      intDeserialized.Should().BeSameAs(intItem);
      doubleDeserialized.Should().BeSameAs(doubleItem);
   }

   [Fact]
   public void Should_roundtrip_generic_key_based_unconstraint_smart_enum()
   {
      var item1 = SmartEnum_GenericKeyBasedUnconstraint<int>.Item1;
      var item2 = SmartEnum_GenericKeyBasedUnconstraint<int>.Item2;

      var bytes1 = MessagePackSerializer.Serialize(item1, cancellationToken: TestContext.Current.CancellationToken);
      var deserialized1 = MessagePackSerializer.Deserialize<SmartEnum_GenericKeyBasedUnconstraint<int>>(bytes1, cancellationToken: TestContext.Current.CancellationToken);
      deserialized1.Should().BeSameAs(item1);

      var bytes2 = MessagePackSerializer.Serialize(item2, cancellationToken: TestContext.Current.CancellationToken);
      var deserialized2 = MessagePackSerializer.Deserialize<SmartEnum_GenericKeyBasedUnconstraint<int>>(bytes2, cancellationToken: TestContext.Current.CancellationToken);
      deserialized2.Should().BeSameAs(item2);

      // Verify serialized value matches the key
      var key1 = MessagePackSerializer.Deserialize<int>(bytes1, cancellationToken: TestContext.Current.CancellationToken);
      key1.Should().Be(1);

      var key2 = MessagePackSerializer.Deserialize<int>(bytes2, cancellationToken: TestContext.Current.CancellationToken);
      key2.Should().Be(2);
   }

   [Fact]
   public void Should_roundtrip_generic_key_based_struct_constraint_smart_enum()
   {
      var item1 = SmartEnum_GenericKeyBasedStructConstraint<int>.Item1;
      var item2 = SmartEnum_GenericKeyBasedStructConstraint<int>.Item2;

      var bytes1 = MessagePackSerializer.Serialize(item1, cancellationToken: TestContext.Current.CancellationToken);
      var deserialized1 = MessagePackSerializer.Deserialize<SmartEnum_GenericKeyBasedStructConstraint<int>>(bytes1, cancellationToken: TestContext.Current.CancellationToken);
      deserialized1.Should().BeSameAs(item1);

      var bytes2 = MessagePackSerializer.Serialize(item2, cancellationToken: TestContext.Current.CancellationToken);
      var deserialized2 = MessagePackSerializer.Deserialize<SmartEnum_GenericKeyBasedStructConstraint<int>>(bytes2, cancellationToken: TestContext.Current.CancellationToken);
      deserialized2.Should().BeSameAs(item2);

      // Verify serialized value matches the key
      var key1 = MessagePackSerializer.Deserialize<int>(bytes1, cancellationToken: TestContext.Current.CancellationToken);
      key1.Should().Be(1);

      var key2 = MessagePackSerializer.Deserialize<int>(bytes2, cancellationToken: TestContext.Current.CancellationToken);
      key2.Should().Be(2);
   }

   [Fact]
   public void Should_roundtrip_serialize_keyed_smart_enum_nested_in_generic_class()
   {
      RoundTrip(SmartEnums_NestedInGenericClass.GenericOuter<int>.KeyedSmartEnum.Item);
   }

   [Fact]
   public void Should_roundtrip_serialize_keyed_value_object_nested_in_generic_class()
   {
      RoundTrip(ValueObjects_NestedInGenericClass.GenericOuter<int>.KeyedValueObject.Create(42));
   }

   [Fact]
   public void Should_roundtrip_serialize_complex_value_object_nested_in_generic_class()
   {
      RoundTrip(ValueObjects_NestedInGenericClass.GenericOuter<int>.ComplexValueObject.Create(42));
   }

   [Theory]
   [InlineData(SmartEnum_EnumKey.Item1)]
   [InlineData(SmartEnum_EnumKey.Item2)]
   [InlineData(SmartEnum_EnumKey.Item3)]
   public void Should_roundtrip_serialize_enum_based_smart_enum(SmartEnum_EnumKey key)
   {
      var item = SmartEnum_EnumBased.Get(key);

      var bytes = MessagePackSerializer.Serialize(item, _options, TestContext.Current.CancellationToken);

      // serialized value is the underlying enum key
      var serializedKey = MessagePackSerializer.Deserialize<SmartEnum_EnumKey>(bytes, _options, TestContext.Current.CancellationToken);
      serializedKey.Should().Be(key);

      var deserialized = MessagePackSerializer.Deserialize<SmartEnum_EnumBased>(bytes, _options, TestContext.Current.CancellationToken);
      deserialized.Should().BeSameAs(item);
   }

   [Fact]
   public void Should_round_trip_all_enum_based_smart_enum_items()
   {
      foreach (var original in SmartEnum_EnumBased.Items)
      {
         RoundTrip(original);
      }
   }

   [Theory]
   [InlineData(ValueObject_EnumKey.Item1)]
   [InlineData(ValueObject_EnumKey.Item2)]
   [InlineData(ValueObject_EnumKey.Item3)]
   public void Should_roundtrip_serialize_enum_based_value_object(ValueObject_EnumKey key)
   {
      var obj = EnumBasedValueObject.Create(key);

      var bytes = MessagePackSerializer.Serialize(obj, _options, TestContext.Current.CancellationToken);

      // serialized value is the underlying enum key
      var serializedKey = MessagePackSerializer.Deserialize<ValueObject_EnumKey>(bytes, _options, TestContext.Current.CancellationToken);
      serializedKey.Should().Be(key);

      var deserialized = MessagePackSerializer.Deserialize<EnumBasedValueObject>(bytes, _options, TestContext.Current.CancellationToken);
      deserialized.Should().Be(obj);
   }

   [Theory]
   [InlineData(ValueObject_FlagsEnumKey.None)]
   [InlineData(ValueObject_FlagsEnumKey.First)]
   [InlineData(ValueObject_FlagsEnumKey.First | ValueObject_FlagsEnumKey.Second)]
   [InlineData(ValueObject_FlagsEnumKey.First | ValueObject_FlagsEnumKey.Second | ValueObject_FlagsEnumKey.Third)]
   public void Should_roundtrip_serialize_flags_enum_based_value_object(ValueObject_FlagsEnumKey key)
   {
      var obj = FlagsEnumBasedValueObject.Create(key);

      var bytes = MessagePackSerializer.Serialize(obj, _options, TestContext.Current.CancellationToken);

      // serialized value is the underlying flags enum key
      var serializedKey = MessagePackSerializer.Deserialize<ValueObject_FlagsEnumKey>(bytes, _options, TestContext.Current.CancellationToken);
      serializedKey.Should().Be(key);

      var deserialized = MessagePackSerializer.Deserialize<FlagsEnumBasedValueObject>(bytes, _options, TestContext.Current.CancellationToken);
      deserialized.Should().Be(obj);
   }

   private static void Roundtrip_serialize_types_with_struct_properties_using_resolver(
      bool skipValueObjectsWithMessagePackFormatter,
      object obj)
   {
      var resolver = CompositeResolver.Create(new ThinktectureMessageFormatterResolver(skipValueObjectsWithMessagePackFormatter), StandardResolver.Instance);
      var options = MessagePackSerializerOptions.Standard.WithResolver(resolver);

      var bytes = MessagePackSerializer.Serialize(obj, options, TestContext.Current.CancellationToken);
      var value = MessagePackSerializer.Deserialize(obj.GetType(), bytes, options, TestContext.Current.CancellationToken);

      value.Should().BeEquivalentTo(obj);
   }

   [ComplexValueObject(DefaultStringComparison = StringComparison.OrdinalIgnoreCase)]
   public partial class ComplexValueObjectWithTwoPropertiesAndKeys
   {
      [MessagePack.Key(0)]
      public decimal Property1 { get; }

      [MessagePack.Key(1)]
      public string Property2 { get; }
   }

   [ComplexValueObject(DefaultStringComparison = StringComparison.OrdinalIgnoreCase)]
   public partial class ComplexValueObjectWith3PropertiesAndKeys
   {
      [MessagePack.Key(0)]
      public decimal Property1 { get; }

      [MessagePack.Key(1)]
      public string Property2 { get; }

      [MessagePack.Key(2)]
      public int Property3 { get; }
   }

   [ComplexValueObject(DefaultStringComparison = StringComparison.OrdinalIgnoreCase)]
   public partial class ComplexValueObjectWithKeysAndGaps
   {
      [MessagePack.Key(2)]
      public decimal Property1 { get; }

      [MessagePack.Key(5)]
      public string Property2 { get; }

      [MessagePack.Key(8)]
      public int Property3 { get; }
   }

   [ComplexValueObject(DefaultStringComparison = StringComparison.OrdinalIgnoreCase)]
   public partial class ComplexValueObjectWithPartialKeys
   {
      public decimal Property1 { get; }

      [MessagePack.Key(5)]
      public string Property2 { get; }

      public int Property3 { get; }

      [MessagePack.Key(7)]
      public bool Property4 { get; }
   }
}
