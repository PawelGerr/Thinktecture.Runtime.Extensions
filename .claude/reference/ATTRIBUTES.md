# Attribute Configuration Reference

This reference lists all constructor arguments and configurable properties for attributes in Thinktecture.Runtime.Extensions.

**Notes**:

- Defaults shown reflect runtime defaults from constructors or property getters
- Some properties only take effect under certain conditions (see descriptions)
- All attributes are in the `Thinktecture` namespace

## Base Attributes (Common Configuration)

### ValueObjectAttributeBase

Base class for `ValueObjectAttribute<TKey>` and `ComplexValueObjectAttribute`.

**Properties**:

| Property                      | Type                      | Default       | Description                                                                                                                                                              |
|-------------------------------|---------------------------|---------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `SkipFactoryMethods`          | `bool`                    | `false`       | Do not generate `Create`, `TryCreate`, `Validate` methods. Also suppresses: `TypeConverter` attribute, `IObjectFactory<T>` implementation, conversion operator from key type, `IParsable<T>` and `ISpanParsable<T>` implementations, all arithmetic operators, and serialization converters (JSON, Newtonsoft, MessagePack) — unless an `[ObjectFactory<T>(UseForSerialization = ...)]` is present |
| `ConstructorAccessModifier`   | `AccessModifier`          | `Private`     | Access modifier for generated constructor                                                                                                                                |
| `CreateFactoryMethodName`     | `string`                  | `"Create"`    | Name for the Create factory method (whitespace resets to default)                                                                                                        |
| `TryCreateFactoryMethodName`  | `string`                  | `"TryCreate"` | Name for the TryCreate factory method (whitespace resets to default)                                                                                                     |
| `SkipToString`                | `bool`                    | `false`       | Skip `ToString()` generation                                                                                                                                             |
| `AllowDefaultStructs`         | `bool`                    | `false`       | Allow `default(struct)` instances (structs only)                                                                                                                         |
| `DefaultInstancePropertyName` | `string`                  | `"Empty"`     | Name of default instance property (structs only, when AllowDefaultStructs = true)                                                                                        |
| `SerializationFrameworks`     | `SerializationFrameworks` | `All`         | Which serialization frameworks to generate integration code for                                                                                                          |
| `SkipEqualityComparison`      | `bool`                    | `false`       | Skip generation of equality members (`Equals`, `GetHashCode`, `==`, `!=`, `IEquatable<T>`) - also sets `ComparisonOperators` and `EqualityComparisonOperators` to `None` |

### UnionAttributeBase

Base class for `AdHocUnionAttribute`, the generic `AdHocUnionAttribute<T1, T2, ...>` and the generic `UnionAttribute<T1, T2, ...>`.

**Properties**:

| Property                      | Type                             | Default             | Description                                                                           |
|-------------------------------|----------------------------------|---------------------|---------------------------------------------------------------------------------------|
| `DefaultStringComparison`     | `StringComparison`               | `OrdinalIgnoreCase` | Default string comparison for union operations                                        |
| `SkipToString`                | `bool`                           | `false`             | Skip `ToString()` generation                                                          |
| `ConstructorAccessModifier`   | `UnionConstructorAccessModifier` | `Public`            | Access modifier for generated constructors and factory methods (ad-hoc unions). Does NOT affect conversion operators (C# requires them to be `public`); disable those separately via `ConversionFromValue = None` |
| `ValueMemberAccessModifier`   | `AccessModifier`                 | `Public`            | Access modifier of the generated `Value` property (ad-hoc unions only). Regular unions have no `Value` property. The generated code still reads the property internally (metadata delegates and the `SwitchPartially` default callback), so a non-public value only hides it from the type's consumers |
| `ValueMemberName`             | `string`                         | `"Value"`           | Name of the generated raw-value property (ad-hoc unions only). Rename it to free the `Value` identifier, for example to hand-write your own `Value` property of a different type in the partial part. All generated internal references (metadata delegates and the `SwitchPartially`/`MapPartially` default callback) follow the rename, so serialization keeps working. An invalid or colliding name surfaces as a normal C# compiler error, matching `KeyMemberName` |
| `DefaultValueHandling`        | `UnionDefaultValueHandling`      | `Disallow`          | Controls how `default(TUnion)` is treated (ad-hoc unions only). `Disallow` (default): the default value is invalid (`TTRESG047` on `default`/`new()`, generated members throw). `MapToFirstMember`: `default(TUnion)` represents the first member (T1), fully usable. `MapToFirstMember` requires a struct union (`TTRESG081`) with a stateless T1 (`TTRESG082`), drops the generated `IDisallowDefaultValue` interface and the uninitialized-throw branches, and generates no named accessor for the default state (hand-write one in the partial part). Implement `IDisallowDefaultValue` manually to keep banning the `default` keyword while the default state stays valid at runtime |
| `ConversionFromValue`         | `ConversionOperatorsGeneration`  | `Implicit`          | Generate implicit conversion operators from member types to union                     |
| `ConversionToValue`           | `ConversionOperatorsGeneration`  | `Explicit`          | Generate explicit conversion operators from union to member types                     |
| `SwitchMethods`               | `SwitchMapMethodsGeneration`     | (varies)            | Configure Switch method generation                                                    |
| `MapMethods`                  | `SwitchMapMethodsGeneration`     | (varies)            | Configure Map method generation                                                       |
| `SwitchMapStateParameterName` | `string?`                        | `"state"`           | Name of state parameter in Switch/Map methods                                         |
| `UseSingleBackingField`       | `bool`                           | `false`             | Use single backing field for all union values (reduces memory, increases type checks) |
| `SkipEqualityComparison`      | `bool`                           | `false`             | Skip generation of equality members (ad-hoc unions only)                              |
| `FactoryMethodGeneration`     | `FactoryMethodGeneration`        | `Default`           | Controls factory method generation: `Default` = auto-detect based on triggers (type parameter, interface, `object`, duplicate type), `None` = suppress all, `Always` = generate for all members unconditionally |
| `SkipCSharpUnion`             | `bool`                           | `false`             | Do not add `[System.Runtime.CompilerServices.UnionAttribute]` (ad-hoc unions only). With `true` the type is no C# 15 union: a pattern tests the instance and not the content, and `HasValue` and `TryGetValue` are not generated. Needed for a configuration that TTRESG086 reports. Together with a user-written union attribute it is error TTRESG085. Changing it on a public type is a breaking change |

**C# 15 union attribute:** in a compilation that supports C# 15 union types, the generator adds `[System.Runtime.CompilerServices.UnionAttribute]` to every ad-hoc union that has no user-written union attribute and no `SkipCSharpUnion = true`. The following settings are obstacles: `ConstructorAccessModifier` other than `Public`, `ConversionFromValue` other than `Implicit`, `ValueMemberName` other than `"Value"`, `ValueMemberAccessModifier` other than `Public`, `SingleBackingFieldType`, a repeated member type, and `TXIsStateless = true` for a reference type, a `Nullable<T>` or a type parameter that is not constrained to a value type. A user-written public constructor with one parameter, a user member `HasValue` or `TryGetValue` that the compiler reads, and a nested interface `IUnionMembers` that the type implements are obstacles as well. With an obstacle the generator adds no attribute and reports error TTRESG086. `NoWarn`, `.editorconfig` and `#pragma` do not affect it. `[SuppressMessage]` hides the message, but the compiler then writes no assembly. The fix is a change of the configuration or `SkipCSharpUnion = true`.

A user can also write `[System.Runtime.CompilerServices.Union]` on an ad-hoc union. Such a union must keep `ConstructorAccessModifier = Public`, `ValueMemberName = "Value"` and `ValueMemberAccessModifier = Public`, must not set `SingleBackingFieldType` or `SkipCSharpUnion = true`, must not repeat a member type, and must not have a stateless reference-type member (TTRESG085). The following configurations compile, but the C# compiler treats them differently from the generated members (warning TTRESG112): `ConversionFromValue` other than `Implicit`, a public constructor with one parameter, a member `HasValue` or `TryGetValue` that the compiler reads, a nested interface `IUnionMembers` that the type implements, and `TXIsStateless = true` for a `Nullable<T>` or for a type parameter that is constrained to neither a reference type nor a value type.

For a union with the attribute, written or generated, the generator adds `HasValue` and `TryGetValue`. With a user-written attribute, `ValueMemberName = "HasValue"` or `ValueMemberName = "TryGetValue"` suppresses the generated member with that name. Without a written attribute, such a `ValueMemberName` is an obstacle, so the generator adds no attribute and no `HasValue` or `TryGetValue`.

## Smart Enum Attributes

### SmartEnumAttribute (Keyless)

For type-safe enums without underlying values.

**Targets**: `class`

**Constructor**:

```csharp
SmartEnumAttribute()
```

**Properties**:

| Property                      | Type                         | Default   | Description                                   |
|-------------------------------|------------------------------|-----------|-----------------------------------------------|
| `EqualityComparisonOperators` | `OperatorsGeneration`        | `Default` | Generation of equality operators (`==`, `!=`). Note: `DefaultWithKeyTypeOverloads` produces the same code as `Default` for keyless enums (no key member to overload with) |
| `SwitchMethods`               | `SwitchMapMethodsGeneration` | `Default` | Switch method generation configuration        |
| `MapMethods`                  | `SwitchMapMethodsGeneration` | `Default` | Map method generation configuration           |
| `SwitchMapStateParameterName` | `string?`                    | `"state"` | Name of state parameter in Switch/Map methods |

### SmartEnumAttribute&lt;TKey&gt;

For type-safe enums with underlying key values (where `TKey : notnull`).

**Targets**: `class`

**Constructor**:

```csharp
SmartEnumAttribute()
```

**Properties**:

| Property                         | Type                            | Default                                         | Description                                                                                                                    |
|----------------------------------|---------------------------------|-------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------|
| `KeyMemberType`                  | `Type`                          | `typeof(TKey)`                                  | Type of the key member (readonly)                                                                                              |
| `KeyMemberAccessModifier`        | `AccessModifier`                | `Public`                                        | Access modifier for key member                                                                                                 |
| `KeyMemberKind`                  | `MemberKind`                    | `Property`                                      | Whether key member is property or field                                                                                        |
| `KeyMemberName`                  | `string`                        | `"_key"` (private field) or `"Key"` (otherwise) | Name of the key member                                                                                                         |
| `SkipIComparable`                | `bool`                          | `false`                                         | Skip `IComparable<T>` implementation (when key not comparable)                                                                 |
| `SkipIParsable`                  | `bool`                          | `false`                                         | Skip `IParsable<T>` implementation; setting to `true` also forces `SkipISpanParsable` to `true`                                |
| `SkipISpanParsable`              | `bool`                          | `false`                                         | Skip `ISpanParsable<T>` implementation; forced to `true` when `SkipIParsable` is `true` (`ISpanParsable<T>` inherits from `IParsable<T>`) |
| `ComparisonOperators`            | `OperatorsGeneration`           | `Default`                                       | Comparison operators (`<`, `<=`, `>`, `>=`) - depends on EqualityComparisonOperators; forced to `None` when `EqualityComparisonOperators` is `None` |
| `EqualityComparisonOperators`    | `OperatorsGeneration`           | `Default`                                       | Equality operators (`==`, `!=`) - coerced upward to at least `ComparisonOperators`                                             |
| `SkipIFormattable`               | `bool`                          | `false`                                         | Skip `IFormattable` implementation (when key not IFormattable)                                                                 |
| `SkipToString`                   | `bool`                          | `false`                                         | Skip `ToString()` generation                                                                                                   |
| `SwitchMethods`                  | `SwitchMapMethodsGeneration`    | `Default`                                       | Switch method generation configuration                                                                                         |
| `MapMethods`                     | `SwitchMapMethodsGeneration`    | `Default`                                       | Map method generation configuration                                                                                            |
| `ConversionToKeyMemberType`      | `ConversionOperatorsGeneration` | `Implicit`                                      | Generate conversion operator from enum to key type                                                                             |
| `ConversionFromKeyMemberType`    | `ConversionOperatorsGeneration` | `Explicit`                                      | Generate conversion operator from key type to enum                                                                             |
| `SerializationFrameworks`        | `SerializationFrameworks`       | `All`                                           | Which serialization frameworks to generate integration code for                                                                |
| `DisableSpanBasedJsonConversion` | `bool`                          | `false`                                         | Disables ReadOnlySpan-based zero-allocation JSON conversion, falling back to string-based conversion (string keys only) |
| `SwitchMapStateParameterName`    | `string?`                       | `"state"`                                       | Name of state parameter in Switch/Map methods                                                                                  |

**Note**: `SkipIParsable = true` automatically forces `SkipISpanParsable = true` because `ISpanParsable<T>` inherits from `IParsable<T>`.

## Value Object Attributes

### ValueObjectAttribute&lt;TKey&gt;

For single-value immutable types (where `TKey : notnull`).

**Targets**: `class` or `struct`

**Inherits**: `ValueObjectAttributeBase`

**Constructor**:

```csharp
ValueObjectAttribute()
```

**Properties**:

| Property                                | Type                            | Default                                             | Description                                                                                                                          |
|-----------------------------------------|---------------------------------|-----------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------|
| `KeyMemberType`                         | `Type`                          | `typeof(TKey)`                                      | Type of the key member (readonly)                                                                                                    |
| `KeyMemberAccessModifier`               | `AccessModifier`                | `Private`                                           | Access modifier for key member                                                                                                       |
| `KeyMemberKind`                         | `MemberKind`                    | `Field`                                             | Whether key member is property or field                                                                                              |
| `KeyMemberName`                         | `string`                        | `"_value"` (private field) or `"Value"` (otherwise) | Name of the key member                                                                                                               |
| `SkipKeyMember`                         | `bool`                          | `false`                                             | Do not generate key member; implement manually (use KeyMemberName to specify name)                                                   |
| `NullInFactoryMethodsYieldsNull`        | `bool`                          | `false`                                             | `Create`/`TryCreate`/`Validate` return null on null input (class + factories only)                                                   |
| `EmptyStringInFactoryMethodsYieldsNull` | `bool`                          | `false`                                             | String-key empty/whitespace yields null (class + factories only; implies NullInFactoryMethodsYieldsNull = true)                      |
| `SkipIComparable`                       | `bool`                          | `false`                                             | Skip `IComparable<T>` implementation (if key not comparable and no custom comparer)                                                  |
| `SkipIParsable`                         | `bool`                          | `false`                                             | Skip `IParsable<T>` implementation (if factories skipped or key not string/IParsable); setting to `true` also forces `SkipISpanParsable` to `true` |
| `SkipISpanParsable`                     | `bool`                          | `false`                                             | Skip `ISpanParsable<T>` implementation; forced to `true` when `SkipIParsable` or `SkipFactoryMethods` is `true`              |
| `AdditionOperators`                     | `OperatorsGeneration`           | `None`                                              | Generate addition operators (`+`) - requires key supports these ops                                                                  |
| `SubtractionOperators`                  | `OperatorsGeneration`           | `None`                                              | Generate subtraction operators (`-`) - requires key supports these ops                                                               |
| `MultiplyOperators`                     | `OperatorsGeneration`           | `None`                                              | Generate multiplication operators (`*`) - requires key supports these ops                                                            |
| `DivisionOperators`                     | `OperatorsGeneration`           | `None`                                              | Generate division operators (`/`) - requires key supports these ops                                                                  |
| `ComparisonOperators`                   | `OperatorsGeneration`           | `Default`                                           | Comparison operators (`<`, `<=`, `>`, `>=`) - depends on EqualityComparisonOperators; forced to `None` when `EqualityComparisonOperators` is `None` |
| `EqualityComparisonOperators`           | `OperatorsGeneration`           | `Default`                                           | Equality operators (`==`, `!=`) - coerced upward to at least `ComparisonOperators`                                                   |
| `SkipIFormattable`                      | `bool`                          | `false`                                             | Skip `IFormattable` implementation (if key not IFormattable)                                                                         |
| `ConversionToKeyMemberType`             | `ConversionOperatorsGeneration` | `Implicit`                                          | Generate implicit conversion operator from value object to key type                                                                  |
| `UnsafeConversionToKeyMemberType`       | `ConversionOperatorsGeneration` | `Explicit`                                          | Generate explicit conversion operator from value object to key type (may throw if validation fails)                                  |
| `ConversionFromKeyMemberType`           | `ConversionOperatorsGeneration` | `Explicit`                                          | Generate explicit conversion operator from key type to value object                                                                  |

**Note**: `SkipIParsable = true` automatically forces `SkipISpanParsable = true` because `ISpanParsable<T>` inherits from `IParsable<T>`.

**Inherits all properties from `ValueObjectAttributeBase`** (see above).

### ComplexValueObjectAttribute

For multi-property immutable types.

**Targets**: `class` or `struct`

**Inherits**: `ValueObjectAttributeBase`

**Properties**:

| Property                  | Type               | Default             | Description                                                            |
|---------------------------|--------------------|---------------------|------------------------------------------------------------------------|
| `DefaultStringComparison` | `StringComparison` | `OrdinalIgnoreCase` | Default string comparison for string members without explicit comparer |

**Inherits all properties from `ValueObjectAttributeBase`** (see above).

## Union Attributes

### AdHocUnionAttribute&lt;T1, T2&gt; through AdHocUnionAttribute&lt;T1, T2, T3, T4, T5&gt;

Ad-hoc unions for 2-5 types (generic syntax).

The generic `UnionAttribute<T1, T2>` through `UnionAttribute<T1, T2, T3, T4, T5>` have the same properties and generate the same code. `AdHocUnionAttribute<T1, T2, ...>` is the recommended attribute; the analyzer reports the suggestion TTRESG1002 with a code fix on `[Union<T1, T2, ...>]`.

**Targets**: `class` or `struct`

**Inherits**: `UnionAttributeBase`

**Properties** (per generic parameter):

| Property                                                      | Type      | Default   | Description                                                                                                                                                                                                                                                                                                                   |
|---------------------------------------------------------------|-----------|-----------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `T1Name`, `T2Name`, ...                                       | `string?` | Type name | Override member name for T1, T2, etc.                                                                                                                                                                                                                                                                                         |
| `T1IsNullableReferenceType`, `T2IsNullableReferenceType`, ... | `bool`    | `false`   | Mark T1, T2, etc. as nullable reference type (no effect for value types). Automatically set to `true` for reference types when `TXIsStateless = true`                                                                                                                                                                         |
| `T1IsStateless`, `T2IsStateless`, ...                         | `bool`    | `false`   | Mark T1, T2, etc. as a stateless type that carries no instance data. Reduces memory by storing only discriminator index. Accessors return `default(T)`. Automatically sets `TXIsNullableReferenceType = true` for reference types. **Recommended: Use struct types for stateless members to avoid null-handling complexity.** A stateless type parameter that is not constrained to a value type (`struct`, `unmanaged`) is annotated as `T?`. |

**Inherits all properties from `UnionAttributeBase`** (see above).

### AdHocUnionAttribute

Ad-hoc unions for 2-5 types (non-generic syntax, alternative to `AdHocUnionAttribute<T1, T2, ...>`).

**Targets**: `class` or `struct`

**Inherits**: `UnionAttributeBase`

**Constructor**:

```csharp
AdHocUnionAttribute(Type t1, Type t2, Type? t3 = null, Type? t4 = null, Type? t5 = null)
```

**Properties**:

| Property                                                                                   | Type      | Default    | Description                                                                                                                                                                                                                                                                                                                   |
|--------------------------------------------------------------------------------------------|-----------|------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `T1`, `T2`                                                                                 | `Type`    | (required) | Required member types                                                                                                                                                                                                                                                                                                         |
| `T3`, `T4`, `T5`                                                                           | `Type?`   | `null`     | Optional member types                                                                                                                                                                                                                                                                                                         |
| `T1Name`, `T2Name`, ..., `T5Name`                                                          | `string?` | Type name  | Override member name for T1, T2, etc.                                                                                                                                                                                                                                                                                         |
| `T1IsNullableReferenceType`, `T2IsNullableReferenceType`, ..., `T5IsNullableReferenceType` | `bool`    | `false`    | Mark T1, T2, etc. as nullable reference type (no effect for value types). Automatically set to `true` for reference types when `TXIsStateless = true`                                                                                                                                                                         |
| `T1IsStateless`, `T2IsStateless`, ..., `T5IsStateless`                                     | `bool`    | `false`    | Mark T1, T2, etc. as a stateless type that carries no instance data. Reduces memory by storing only discriminator index. Accessors return `default(T)`. Automatically sets `TXIsNullableReferenceType = true` for reference types. **Recommended: Use struct types for stateless members to avoid null-handling complexity.** A stateless type parameter that is not constrained to a value type (`struct`, `unmanaged`) is annotated as `T?`. |

**Inherits all properties from `UnionAttributeBase`** (see above).

### RegularUnionAttribute (Regular, Inheritance-Based)

For inheritance-based unions with derived types.

The non-generic `UnionAttribute` has the same properties and generates the same code. `RegularUnionAttribute` is the recommended attribute; the analyzer reports the suggestion TTRESG1002 with a code fix on `[Union]`.

**Targets**: `class`

**Constructor**:

```csharp
RegularUnionAttribute()
```

**Properties**:

| Property                      | Type                                 | Default    | Description                                                                                |
|-------------------------------|--------------------------------------|------------|--------------------------------------------------------------------------------------------|
| `SwitchMethods`               | `SwitchMapMethodsGeneration`         | `Default`  | Switch method generation configuration                                                     |
| `MapMethods`                  | `SwitchMapMethodsGeneration`         | `Default`  | Map method generation configuration                                                        |
| `ConversionFromValue`         | `ConversionOperatorsGeneration`      | `Implicit` | Generate implicit conversion operators from derived types to union                         |
| `SwitchMapStateParameterName` | `string?`                            | `"state"`  | Name of state parameter in Switch/Map methods                                              |
| `NestedUnionParameterNames`   | `NestedUnionParameterNameGeneration` | `Default`  | Controls how parameter names are generated for nested Regular Unions in Switch/Map methods |

**NestedUnionParameterNames Values**:

- **`Default` (0)**: Includes intermediate type names in parameter names (e.g., `failureNotFound` for `Failure.NotFound`). Ensures uniqueness but results in longer names. **This is backward compatible and the current behavior.**
- **`Simple` (1)**: Uses only the final type name (e.g., `notFound` for `Failure.NotFound`). Shorter and more readable, but **two cases with the same name collide**.

With `Default`, the name is built from the containing types of the case plus the type name. The containing types of the union and the union itself are left out only when the case is nested in the union (`RegularUnionTypeMemberState.UnionPrefixLength`). Therefore a case `Errors.NotFound` of a closed union outside the union type gets `errorsNotFound`, a top-level case `NotFound` gets `notFound`, and `B.NotFound` for the union `A.Result` gets `bNotFound`. The namespace is never part of the name. Two cases with the same parameter name in one generated `Switch` or `Map` signature are error TTRESG089 of the source generator, in both modes, and the union then gets no generated code.

**Example**:

```csharp
// Default mode (backward compatible)
[RegularUnion]
public partial class ApiResponse
{
   public sealed class Success : ApiResponse;

   public abstract partial class Failure : ApiResponse
   {
      private Failure() { }
      public sealed class NotFound : Failure;
   }
}
// Generated parameter names: success, failureNotFound

// Simple mode (shorter names)
[RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
public partial class ApiResponse
{
   public sealed class Success : ApiResponse;

   public abstract partial class Failure : ApiResponse
   {
      private Failure() { }
      public sealed class NotFound : Failure;
   }
}
// Generated parameter names: success, notFound
```

**⚠️ Warning**: Using `Simple` mode can cause compilation errors if multiple nested unions contain types with the same name. The C# compiler will report duplicate parameter errors. In such cases, use `Default` mode or rename the conflicting types.

## Object Factory Attribute

### ObjectFactoryAttribute&lt;T&gt;

For types with custom factories for parsing/serialization. When `T` is `ReadOnlySpan<char>` and `UseForSerialization = SerializationFrameworks.SystemTextJson`, enables zero-allocation JSON deserialization by transcoding UTF-8 JSON bytes directly to `ReadOnlySpan<char>` instead of allocating a `string`.

**Targets**: `class` or `struct`

**AllowMultiple**: `true` (can apply multiple times with different types)

**Constructor**:

```csharp
ObjectFactoryAttribute()
```

**Properties**:

| Property                      | Type                      | Default     | Description                                                         |
|-------------------------------|---------------------------|-------------|---------------------------------------------------------------------|
| `Type`                        | `Type`                    | `typeof(T)` | Value type the factory accepts (readonly)                           |
| `UseForSerialization`         | `SerializationFrameworks` | `None`      | Which serialization frameworks should use this factory/type         |
| `UseWithEntityFramework`      | `bool`                    | `false`     | Enable EF Core integration for this factory                         |
| `UseForModelBinding`          | `bool` (init-only)        | `false`     | Enable ASP.NET Core model binding                                   |
| `HasCorrespondingConstructor` | `bool` (init-only)        | `false`     | Indicates presence of a single-parameter constructor of type `Type`. Used **only by EF Core** to bypass validation when loading from DB. **Not allowed on Smart Enums** (TTRESG060) |

**Ref struct value types**: When `T` is a ref struct (any ref struct, for example `ReadOnlySpan<char>` or `ReadOnlySpan<byte>`), `UseWithEntityFramework` and `UseForModelBinding` must not be set -- a ref struct cannot be the generic value type argument of an EF Core value converter or of ASP.NET Core model binding. This is TTRESG078 (Error). A `ReadOnlySpan<char>` factory may still set `UseForSerialization = SerializationFrameworks.SystemTextJson`. Setting `UseForSerialization` to MessagePack or Newtonsoft.Json on a ref-struct factory, or to System.Text.Json on a ref struct other than `ReadOnlySpan<char>`, is ignored at runtime and reported as TTRESG108 (Warning).

## Additional Attributes

### KeyMemberEqualityComparerAttribute&lt;TAccessor, TKey&gt;

Specify custom equality comparer for key member. `TAccessor` must implement `IEqualityComparerAccessor<TKey>`.

**Usage**:

```csharp
[ValueObject<string>]
[KeyMemberEqualityComparer<ComparerAccessors.StringOrdinal, string>]
public partial class ProductId { }
```

### KeyMemberComparerAttribute&lt;TAccessor, TKey&gt;

Specify custom comparer for key member (for ordering). `TAccessor` must implement `IComparerAccessor<TKey>`.

### MemberEqualityComparerAttribute&lt;T, TMember&gt;

Specify custom equality comparer for a specific member in complex value objects. `T` must implement `IEqualityComparerAccessor<TMember>`.

**Usage**:

```csharp
[ComplexValueObject]
public partial class Person
{
    [MemberEqualityComparer<ComparerAccessors.StringOrdinalIgnoreCase, string>]
    public string Name { get; }
}
```

### IgnoreMemberAttribute

Exclude member from equality/comparison in complex value objects.

**Usage**:

```csharp
[ComplexValueObject]
public partial class DateRange
{
    public DateTime Start { get; }
    public DateTime End { get; }

    [IgnoreMember]
    public int DurationInDays => (End - Start).Days;  // Not part of equality
}
```

### ValidationErrorAttribute

Mark a type as a validation error (implements `IValidationError`).

### UseDelegateFromConstructorAttribute

Inject delegate parameters into constructor from partial methods.

**Properties**:

| Property       | Type      | Default | Description                               |
|----------------|-----------|---------|-------------------------------------------|
| `DelegateName` | `string?` | `null`  | Override the name of the delegate parameter |

**Usage**:

```csharp
[SmartEnum<int>]
public partial class Status
{
    [UseDelegateFromConstructor]
    private static partial Func<Status, string> GetDisplayText();

    // Constructor will receive Func<Status, string> parameter
}
```

### UnionSwitchMapOverloadAttribute

Customize generated Switch/Map overloads for regular unions. `AllowMultiple = true`.

**Properties**:

| Property | Type     | Default | Description                                              |
|----------|----------|---------|----------------------------------------------------------|
| `StopAt` | `Type[]` | `[]`    | Types at which to stop generating Switch/Map overloads   |

## Enums

### AccessModifier

- `Public`
- `Internal`
- `Private`
- `Protected`
- `ProtectedInternal`
- `PrivateProtected`

### MemberKind

- `Property`
- `Field`

### OperatorsGeneration

- `Default`: Generate default set of operators
- `DefaultWithKeyTypeOverloads`: Generate default operators + overloads taking key type
- `None`: Skip operator generation

### ConversionOperatorsGeneration

- `Implicit`: Generate implicit conversion operator
- `Explicit`: Generate explicit conversion operator
- `None`: Skip conversion operator generation

### SwitchMapMethodsGeneration

- `Default`: Generate default Switch/Map methods
- `DefaultWithPartialOverloads`: Generate default + partial overloads (`SwitchPartially`/`MapPartially`)
- `None`: Skip Switch/Map generation

### SerializationFrameworks

Flags enum:

- `None`
- `SystemTextJson`
- `NewtonsoftJson`
- `MessagePack`
- `All` (default)

### UnionConstructorAccessModifier

- `Public`
- `Internal`
- `Private`

### FactoryMethodGeneration

Controls whether factory methods (`Create{MemberName}`) are generated for ad-hoc union members.

- `Default` (0): Auto-detect — generate factory methods for all members when any member triggers it (type parameter, interface, `System.Object`, or duplicate type)
- `None` (1): Suppress all factory method generation, even when triggers are present. The user must provide custom creation methods for members that cannot have conversion operators (e.g., type parameters)
- `Always` (2): Generate factory methods for all members regardless of triggers

### NestedUnionParameterNameGeneration

Controls how parameter names are generated in Switch/Map methods for nested Regular Union types.

- `Default` (0): Includes intermediate type names in parameter names (e.g., `failureNotFound` for `Failure.NotFound`). Ensures uniqueness, backward compatible.
- `Simple` (1): Uses only the final type name (e.g., `notFound` for `Failure.NotFound`). Shorter names but can cause conflicts if multiple nested unions have same-named types.

## ISpanParsable Implementation Details

When a key type implements `ISpanParsable<TKey>`, the smart enum or value object automatically implements `ISpanParsable<T>` for zero-allocation parsing.

### Key Features

- **Zero-allocation parsing**: No string allocation when parsing from `ReadOnlySpan<char>`
- **Automatic generation**: Enabled when key type implements `ISpanParsable<TKey>`
- **Culture support**: Full `IFormatProvider` parameter threading
- **Custom types**: Works with custom structs/classes implementing `ISpanParsable<T>`
- **Object factory override**: Can be overridden with `[ObjectFactory<ReadOnlySpan<char>>]`

### Generated Methods

```csharp
public static MyEnum Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
{
    // Parses key using StaticAbstractInvoker.ParseValue<TKey>(s, provider)
    // Validates key exists in enum
    // Returns enum instance or throws FormatException
}

public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out MyEnum? result)
{
    // Same logic but returns false instead of throwing
}
```

### Supported Key Types

- Numeric: `int`, `long`, `decimal`, `byte`, `short`, `uint`, `ulong`, `ushort`, `double`, `float`, `sbyte`
- Date/Time: `DateTime`, `DateTimeOffset`, `TimeSpan`
- Other: `Guid`, `Version`, `string`
- Custom types implementing `ISpanParsable<T>`

### Known Limitations

1. **String-keyed value objects**: Missing optimized `Validate(ReadOnlySpan<char>, ...)` overload
    - Impact: String-keyed value objects allocate string during ISpanParsable parsing
    - Smart enums have the optimized overload

2. **Error messages for generic types**: Show base type name only, not full generic signature
    - Example: `"Unable to parse MyType"` instead of `"Unable to parse MyType<T>"`
