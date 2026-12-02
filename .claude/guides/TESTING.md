# Testing Guide

This guide provides comprehensive testing strategy and organization rules for Thinktecture.Runtime.Extensions.

## Testing Frameworks

### xUnit

Primary testing framework for all unit and integration tests.

**Key attributes**:

- `[Fact]`: Single test case
- `[Theory]`: Parameterized test with `[InlineData]` or `[MemberData]`
- `[Collection]`: Group tests that share fixtures

### AwesomeAssertions

Fluent assertion library (uses same API as FluentAssertions).

**Common assertions**:

```csharp
result.Should().Be(expected);
result.Should().NotBeNull();
collection.Should().HaveCount(3);
collection.Should().Contain(item);
action.Should().Throw<ArgumentException>().WithMessage("*invalid*");
```

### Verify.XunitV3

Snapshot testing framework for verifying complex outputs (especially generated code).

**Usage**:

```csharp
[Fact]
public Task Should_generate_expected_code()
{
    var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source);
    return Verify(output);
}
```

**Verified files**:

- Created as `*.verified.txt` files next to test files
- Committed to source control
- Automatically compared on test runs

## Testing Strategy

### Test Pattern: Arrange-Act-Assert

All tests should follow the AAA pattern:

```csharp
[Fact]
public void Should_return_correct_value_when_valid_input()
{
    // Arrange
    var input = "test";
    var expected = "TEST";

    // Act
    var result = input.ToUpper();

    // Assert
    result.Should().Be(expected);
}
```

### Theory vs. Individual Tests

**Analyze before creating separate tests**. Use `[Theory]` when:

- Multiple inputs produce different outputs using same logic
- Testing boundary conditions (null, empty, max values)
- Testing combinations of parameters

```csharp
[Theory]
[InlineData(1, 2, 3)]
[InlineData(0, 0, 0)]
[InlineData(-1, -2, -3)]
public void Should_add_numbers_correctly(int a, int b, int expected)
{
    var result = a + b;
    result.Should().Be(expected);
}
```

**Use separate `[Fact]` tests when**:

- Tests have significantly different arrange or assert logic
- Test names need to be descriptive of specific scenarios
- Each test case requires different setup or teardown

### Edge Cases

**Always test edge cases**:

- Null values (for reference types)
- Empty strings/collections
- Boundary values (`int.MaxValue`, `int.MinValue`, `DateTime.MinValue`, etc.)
- Invalid inputs (wrong format, out of range)
- Culture-specific scenarios (for parsing/formatting)

## Test Project Organization

### Overview

The test suite is organized into multiple projects, each with a specific purpose:

1. **`Thinktecture.Runtime.Extensions.SourceGenerator.Tests`**: Tests for the source generators themselves. Analyzer and code fix tests are in `Thinktecture.Runtime.Extensions.Analyzers.Tests`, refactoring tests in `Thinktecture.Runtime.Extensions.Refactorings.Tests`
2. **`Thinktecture.Runtime.Extensions.Tests.Shared`**: Compilation smoke tests
3. **`Thinktecture.Runtime.Extensions.Tests`**: Core runtime functionality tests
4. **Framework integration test projects**: Tests for specific framework integrations (JSON, MessagePack, Newtonsoft.Json, EF Core 9/10/11, ASP.NET Core, Swashbuckle including 3.0 and 3.1 variants)
5. **`Thinktecture.Runtime.Extensions.CSharp15.Tests`**: Runtime tests that need C# 15 (`union`, `closed`). All other test projects compile with the default language version of each target framework (C# 13 on net9.0, C# 14 on net10.0, C# 15 on net11.0).

### Thinktecture.Runtime.Extensions.Tests.Shared

**Purpose**: Compilation smoke testing - simple type declarations that verify source generators produce compilable code.

**CRITICAL FOR NEW FEATURES**: When adding a new feature, **always create new test types in this project** that exercise the new feature configuration. Test types that need C# 15 syntax go into `Thinktecture.Runtime.Extensions.CSharp15.Tests` instead, because this project compiles with the default language version of each target framework, C# 13 on net9.0, C# 14 on net10.0 and C# 15 on net11.0 (see "C# 15 Test Sources"). Test types and test code outside `CSharp15.Tests` must therefore compile as C# 13. On net11.0 a regular union of this project without a modifier is generated as `closed`, because the project compiles as C# 15 there and .NET 11 has `IsClosedTypeAttribute`. For the same reason every ad hoc union of this project without an obstacle is a C# union on net11.0, because .NET 11 has `UnionAttribute`. An ad hoc union with an obstacle (for example a non-public `ConstructorAccessModifier` or a stateless reference-type member) sets `SkipCSharpUnion = true`, because the build otherwise fails with TTRESG086. A new test type with such a configuration needs the setting as well. Three unions are declared `abstract` (`ApiResponse.Failure`, `ApiResponseWithSimpleNaming.Failure`, `PartiallyKnownDateSerializable`), and a `#pragma warning disable TTRESG111` at each of these declarations suppresses the warning.

**Key characteristics**:

- These are **partial type declarations** with attributes
- Minimal implementation (often just the attribute decoration)
- If the project builds successfully, the source generator produces valid C# code
- These types virtually guarantee compilation correctness
- The project treats nullable warnings as errors (`WarningsAsErrors` with `nullable`). Generated files enable nullable themselves, so every test type is a compile test for nullable warnings in generated code
- Other test projects reference and test these types

**Organization**:

- **`TestEnums/`**: Smart enum test types (e.g., `SmartEnum_ClassBased.cs`, `SmartEnum_CaseSensitive.cs`)
- **`TestValueObjects/`**: Value object test types (e.g., `IntBasedStructValueObject.cs`, `StringBasedReferenceValueObject.cs`)
- **`TestAdHocUnions/`**: Ad-hoc union test types
- **`TestRegularUnions/`**: Regular union test types

**Pattern**:

```csharp
[ValueObject<int>(KeyMemberKind = MemberKind.Property,
                  KeyMemberName = "Property",
                  KeyMemberAccessModifier = AccessModifier.Public)]
public partial struct IntBasedStructValueObject;
```

**Notable test types for span-based JSON deserialization**:

- `TestEnums/SmartEnum_StringBased_WithDisabledSpanBasedJsonConversion.cs`: Compilation test verifying that `DisableSpanBasedJsonConversion = true` on a string-based Smart Enum produces compilable generated code that falls back to string-based JSON deserialization
- `TestValueObjects/ComplexValueObjectWithReadOnlySpanBasedObjectFactoryForJson.cs`: Compilation test verifying that a complex value object with `[ObjectFactory<ReadOnlySpan<char>>]` produces compilable generated code supporting span-based JSON deserialization

**Best practices**:

- Create separate types for each meaningful feature variation or configuration
- Name types descriptively to indicate what feature/configuration they test
- Keep implementations minimal - focus on compilation verification

## Test Organization

### Folder Structure

Tests should mirror source code structure:

```
Source: src/Thinktecture.Runtime.Extensions/Ns1/Ns2/MyClass.cs
Tests:  test/Thinktecture.Runtime.Extensions.Tests/Ns1/Ns2/MyClassTests/
```

### File Organization Rules

**1. Check for Existing Test Classes FIRST**

Before creating a new test file, search for existing test classes that test:

- The same class/method
- Related functionality
- The same feature area

**2. Add to Existing Test Classes When Appropriate**

Add new tests to existing test classes when:

- Testing the same method with different scenarios
- Testing closely related functionality
- The test logically belongs with existing tests

**3. Create New Test Classes Only When Necessary**

Create a new test class/file when:

- No fitting existing test class exists
- Testing a different public member of a class
- Testing a completely separate feature

### Ideal Structure

```
test/Project.Tests/
  MyClassTests/
    MyMethod.cs              // Tests for MyClass.MyMethod
    MyOtherMethod.cs         // Tests for MyClass.MyOtherMethod
    Constructor.cs           // Tests for MyClass constructor
```

**Consolidate related test cases** in the same file rather than creating many tiny files.

## Testing Generated Code

### CompilationTestBase

Use `SourceGeneratorTestsBase` for testing source generators:

```csharp
public class MyGeneratorTests : SourceGeneratorTestsBase
{
    [Fact]
    public Task Should_generate_smart_enum()
    {
        var source = @"
            namespace Thinktecture.Tests
            {
                [SmartEnum<int>]
                public partial class TestEnum
                {
                    public static readonly TestEnum Item1 = new(1);
                }
            }
        ";

        var output = GetGeneratedOutput<SmartEnumSourceGenerator>(source);

        return Verify(output);
    }
}
```

### Compilation Creation

`CompilationTestBase` provides:

- **`GetGeneratedOutput<T>`** (in `SourceGeneratorTestsBase`): Compiles source, runs generator, returns output (synchronous, not async)
- **`CreateCompilation`**: Creates `CSharpCompilation` with references
- References of `CreateCompilation`: the reference assemblies of .NET 9 and the runtime library `Thinktecture.Runtime.Extensions`. `GetGeneratedOutput<T>` references the reference assemblies of .NET 9, the generator and the assemblies that the test passes (see "Reference Assemblies of Test Compilations").

### Reference Assemblies of Test Compilations

Every in-memory test compilation references the reference assemblies of .NET 9 (package `Microsoft.NETCore.App.Ref` 9.0.0), on net9.0, net10.0 and net11.0. The exceptions are `FrameworkNet100`, `FrameworkNet110`, the compilations without references of the `TypedMemberStateFactoryProvider` tests, and one test of `TypedMemberStateFactoryTests`, all named below. Therefore a generator, analyzer or refactoring test has the same result on every test target framework, and a snapshot test has one snapshot file. `TestReferenceAssemblies` in `RoslynTests.Shared` provides them:

- `TestReferenceAssemblies.Net90` is the `ReferenceAssemblies` value of `AnalyzerVerifier`, `CodeFixVerifier` and `CodeRefactoringVerifier`.
- `TestReferenceAssemblies.Framework` and `TestReferenceAssemblies.With(...)` are the references of a hand-built `CSharpCompilation`. `SourceGeneratorTestsBase` and `CompilationTestBase` use them. `CompilationTestBase` adds the runtime library `Thinktecture.Runtime.Extensions`.
- `TestReferenceAssemblies.FrameworkNet100` and `TestReferenceAssemblies.FrameworkNet110` have the reference assemblies of .NET 10 and of .NET 11. Use them only for a test whose subject depends on the major version of the framework. These tests are the tests of `TypedMemberStateFactoryProvider`, because the provider stores the factory of .NET 9, of .NET 10 and of .NET 11 each in its own field, and the factories of the other versions in a dictionary.
- The tests of `TypedMemberStateFactoryProvider` also use compilations without references. The test `Should_return_null_when_compilation_has_error_type_for_System_Object` uses such a compilation, so that `System.Object` is an error type. The test of the dictionary declares `System.Object` itself in such a compilation (`CreateCompilationWithOwnCoreLibrary`) and uses major versions that no reference set has, because the provider keeps the first factory of a version for the whole test process.

Rules:

- Do not take references from the test host (`AppDomain.CurrentDomain.GetAssemblies()`, `typeof(object).Assembly.Location`, `TRUSTED_PLATFORM_ASSEMBLIES`). The content of the host assemblies depends on the target framework of the test run, for example .NET 11 ships `IsClosedTypeAttribute`. The only exception is the test `Guid_and_Uri_of_implementation_assemblies_should_use_cached_state` in `TypedMemberStateFactoryTests`. It covers the implementation assemblies `System.Private.CoreLib.dll` and `System.Private.Uri.dll`, and it creates its factory with `TypedMemberStateFactory.Create` and not through `TypedMemberStateFactoryProvider`, so that it does not change the shared cache.
- Pass every other assembly that the test source needs explicitly, for example `typeof(MessagePack.Formatters.IMessagePackFormatter).Assembly`. No assembly is referenced only because the test host has loaded it.
- A framework assembly in the passed list (for example `typeof(JsonConverterAttribute).Assembly`) is skipped in every harness, because the reference assemblies contain it already. Do not pass framework assemblies in new tests.
- An assembly that a test passes must be built for net9.0 or lower, otherwise the compiler reports CS1705. Therefore `Analyzers.Tests` and `Refactorings.Tests` reference the net9.0 build of `Tests.Shared` on every target framework.
- The project file of `RoslynTests.Shared` downloads the packages during the restore (target `DownloadReferenceAssembliesOfTestCompilations`). The versions there and in `TestReferenceAssemblies` must be the same. A test run needs no network after a restore.
- The compile check of a generator test proves that generated code compiles against the API of .NET 9. A change of a newer framework that breaks generated code shows only in the projects that compile for that framework: `Tests.Shared`, `CSharp15.Tests` and the runtime test projects.

### Testing Attributes

**Use real attributes** from the library:

- `SmartEnumAttribute<T>`
- `ValueObjectAttribute<T>`
- `ComplexValueObjectAttribute`
- `RegularUnionAttribute`
- `AdHocUnionAttribute<T1, T2>`
- `AdHocUnionAttribute`
- `ObjectFactoryAttribute<T>`

**Do not create fake library attributes** in test code. For the compiler support types of C# 15 see "C# 15 Test Sources".

### C# 15 Test Sources

The Roslyn test harnesses `SourceGeneratorTestsBase`, `AnalyzerVerifier`, `CodeFixVerifier` and `CodeRefactoringVerifier` compile test sources as C# 15, because the Roslyn test projects use Roslyn 5.12.0 (`test/Directory.Packages.props`) and the harnesses use its default language version. `CompilationTestBase` parses with `LanguageVersion.Preview`, which accepts C# 15 as well.

A test source that uses `union` or `closed` follows these rules:

- Append `CSharp15Polyfills.Source` to the source. The reference assemblies of the test compilations (see "Reference Assemblies of Test Compilations") lack the compiler support types `UnionAttribute`, `IUnion` and `IsClosedTypeAttribute` in `System.Runtime.CompilerServices`. These types come only from that constant. Do not declare them by hand in a test source.
- Use a block-scoped namespace in the source. The constant contains a block-scoped namespace, and a file cannot mix both forms (CS8955).
- A code fix test and a refactoring test append the constant to the input and to the expected text.
- A source whose namespace is outside `Thinktecture` and that contains `using Thinktecture;`, `using System.Runtime.CompilerServices;` and the unqualified attribute `[Union]` does not compile (CS0104), the same as on .NET 11. Inside `namespace Thinktecture.Tests` the unqualified `[Union]` binds to `Thinktecture.UnionAttribute` without a diagnostic, because the enclosing namespace is searched before the `using` directives. Therefore write `[System.Runtime.CompilerServices.Union]` in full when the test means the attribute of .NET. `[AdHocUnion<T1, T2>]` is not affected.
- The constant also decides the header of a generated regular union. A regular union without a modifier gets `closed` in the generated output when the source contains `CSharp15Polyfills.Source`, and `abstract` when it does not, because `SupportsClosedTypes` requires an accessible `IsClosedTypeAttribute`. This rule holds on every test target framework, because the reference assemblies of .NET 9 have no `IsClosedTypeAttribute`.
- For a case that must compile as C# 14, use `GetGeneratedOutputs<T>(source, LanguageVersion, ...)` of `SourceGeneratorTestsBase` or the overload of `AnalyzerVerifier.VerifyAnalyzerAsync` with a `LanguageVersion` parameter.
- Put the test into a file named `CSharp15*.cs`. The same rule applies to test code that uses Roslyn API newer than 5.0.0, for example `UnionDeclarationSyntax`. Reason: the product compiles against Roslyn 5.0.0, and all other test files must stay runnable against Roslyn 5.0.0.
- The constant also makes every ad hoc union of the source a C# union, unless the union has `SkipCSharpUnion = true` or an obstacle. The generator then adds `[global::System.Runtime.CompilerServices.UnionAttribute]` to the generated part, and `HasValue` and `TryGetValue`. For an ad hoc union with an obstacle the generator reports error TTRESG086. `GetGeneratedOutputs` asserts that the generator reports no error, therefore a test that expects TTRESG086 uses `GetGeneratedOutputsWithDiagnostics` and reads `GeneratorDiagnostics`. The overload of `GetGeneratedOutputsWithDiagnostics` with several `(Path, Source)` pairs puts parts of one type into separate files. A source without the constant gets no union attribute, because the reference assemblies of .NET 9 have no `UnionAttribute`.
- A generator test whose source has an ad hoc union with a user-written `[System.Runtime.CompilerServices.Union]` passes two compiler messages as `expectedCompilerErrors` (see `_INPUT_ERRORS` in `CSharp15AdHocUnionSourceGeneratorTests`). Reason: the compiler requires constructors and the property `Value` of a union type, and the input compilation of a generator test does not contain them, because they are generated (CS9385, CS9386). A union attribute that the generator emits needs no `_INPUT_ERRORS`, because the input compilation does not contain it.
- `CSharp15AdHocUnionSemanticsWarningTests` (TTRESG112) does not use `SourceGeneratorTestsBase`. Its private runner does not assert the compiler errors of the input compilation, because a source with a written `[System.Runtime.CompilerServices.Union]` has such errors by definition, and some rows do not compile as a C# union at all. The tests assert only the diagnostics of the generator. The runner takes its references from `TestReferenceAssemblies`, the same as `SourceGeneratorTestsBase`.
- `CSharpUnionObstacleRows` (`RoslynTests.Shared`) lists the six configurations that TTRESG085 and TTRESG086 share: a non-public `ConstructorAccessModifier`, a renamed value property, a non-public `ValueMemberAccessModifier`, `SingleBackingFieldType`, a duplicated member type, and a stateless reference-type member. The generator tests expect TTRESG086 for each row, and the analyzer tests expect TTRESG085 for each row with a written attribute. A new obstacle that both rules know gets a row there.

```csharp
var source = """
   namespace Thinktecture.Tests
   {
      public sealed record Cat(string Name);
      public sealed record Dog(string Name);
      public union NativePet(Cat, Dog);
   }
   """ + CSharp15Polyfills.Source;
```

Test code may use Roslyn 5.12 API. Product code must not use it; product code detects C# 15 syntax by text (keyword text `union`, modifier text `closed`) and the language version by its numeric value (`LanguageVersion` 1500 is C# 15).

Runtime behavior under C# 15 is tested in `Thinktecture.Runtime.Extensions.CSharp15.Tests`. Declare test types that need C# 15 syntax in that project and not in `Tests.Shared`, because `Tests.Shared` must compile as C# 13, the language version of its target framework net9.0. `CSharp15.Tests` compiles with `LangVersion` 15 and runs on net9.0, net10.0 and net11.0. Its internal polyfills of the compiler support types are in `CompilerSupportTypes.cs`.

## Testing Analyzers

### Diagnostic Tests

Test that analyzers produce expected diagnostics:

```csharp
[Fact]
public async Task Should_report_diagnostic_when_type_not_partial()
{
    var source = @"
        [SmartEnum<int>]
        public class TestEnum { }  // Missing 'partial'
    ";

    var compilation = await CreateCompilationAsync(source);
    var diagnostics = await GetDiagnosticsAsync(compilation, new MyAnalyzer());

    diagnostics.Should().ContainSingle()
        .Which.Id.Should().Be("TTRESG001");
}
```

An analyzer that needs generated code, for example the coverage analyzer of TTRESG090, which reads the case list of the generated metadata, uses the overload of `AnalyzerVerifier.VerifyAnalyzerAsync` with the parameter `Type[] generators`. It runs the given source generators before the analyzer, expects a generator diagnostic like a compiler diagnostic, and does not compare the generated sources. The test generators in `Analyzers.Tests/Verifiers/DerivedClassEmittingGenerator.cs` cover generated declarations: `DerivedClassEmittingGenerator` emits a class that only a source generator declares, and `PartialClassEmittingGenerator` emits a second declaration of a partial class that the test also declares in user code.

### Code Fix Tests

Test that code fix providers produce correct fixes:

```csharp
[Fact]
public async Task Should_add_partial_keyword()
{
    var source = @"
        [SmartEnum<int>]
        public class TestEnum { }
    ";

    var expected = @"
        [SmartEnum<int>]
        public partial class TestEnum { }
    ";

    await VerifyCodeFixAsync(source, expected, new MyCodeFixProvider());
}
```

A code fix for a diagnostic that a source generator reports (for example TTRESG086) uses the overload of `CodeFixVerifier.VerifyCodeFixAsync` with the parameter `Type[] generators` (see `CSharp15_TTRESG086_AdHocUnionNotCompatibleWithCSharpUnion`). The overload runs the given generators through `GetSourceGenerators()` of the test class and expects the generator diagnostic like a compiler diagnostic. It sets `TestBehaviors.SkipGeneratedSourcesCheck`, therefore the generated sources are not compared. `AdHocUnionSourceGenerator` needs `AnnotationsSourceGenerator` as a second generator, because the generated code uses its annotations. `Analyzers.Tests` has a project reference to the source generator project for these tests. The analyzer assembly and the generator assembly both contain the public types of `Roslyn.Sources` (for example `Thinktecture.CodeAnalysis.Constants` and the extension classes), therefore a test file of `Analyzers.Tests` that names such a type can get CS0433, and a call of such an extension method can get CS0121. In that case, give the generator reference `Aliases="generator"` and write `extern alias generator;` in the test file that needs a generator type.

## Testing Serialization

### JSON Serialization (System.Text.Json)

```csharp
[Fact]
public void Should_serialize_and_deserialize_smart_enum()
{
    // Arrange
    var options = new JsonSerializerOptions();
    options.Converters.Add(new ThinktectureJsonConverterFactory());
    var value = TestEnum.Item1;

    // Act
    var json = JsonSerializer.Serialize(value, options);
    var deserialized = JsonSerializer.Deserialize<TestEnum>(json, options);

    // Assert
    deserialized.Should().Be(value);
}
```

#### Zero-Allocation Span-Based JSON Deserialization

String-based Smart Enums and Value Objects support zero-allocation JSON deserialization via `ThinktectureSpanParsableJsonConverter`. This converter avoids allocating a `string` during deserialization by reading the UTF-8 JSON payload directly into a `ReadOnlySpan<char>` and calling `ISpanParsable<T>.Parse`.

**Key test areas**:

- **`ThinktectureSpanParsableJsonConverter` tests** (`SpanParsableJsonConverterTests.cs`): Verify that types implementing `ISpanParsable<T>` are deserialized through the span-based path. Test both `ThinktectureSpanParsableJsonConverterFactory` (standalone) and the integration through `ThinktectureJsonConverterFactory`.
- **`Utf8JsonReaderHelper` tests** (`Utf8JsonReaderHelperTests.cs`): Verify correct UTF-8 byte to `ReadOnlySpan<char>` conversion, including multi-byte characters, empty strings, and edge cases. This helper is the core of the zero-allocation path.
- **Opt-out via `DisableSpanBasedJsonConversion`**: Smart Enums can disable span-based JSON conversion by setting `DisableSpanBasedJsonConversion = true` on the `[SmartEnum<T>]` attribute. Test that the generated JSON converter falls back to string-based deserialization. The compilation test type `SmartEnum_StringBased_WithDisabledSpanBasedJsonConversion` verifies the generated code compiles correctly.
- **Value objects with `[ObjectFactory<ReadOnlySpan<char>>]`**: Value objects that declare a `ReadOnlySpan<char>`-based object factory also get span-based JSON deserialization. The compilation test type `ComplexValueObjectWithReadOnlySpanBasedObjectFactoryForJson` verifies this path. Snapshot tests in `JsonObjectFactoryCodeGeneratorFactoryTests` verify the generated converter code.
- **Source generator snapshot tests**: `Generate.Snapshot_StringKeyWithSpanJsonConverter.verified.txt` verifies the generated JSON converter includes the span-based deserialization code path.

**Benchmarks**: `SmartEnumJsonDeserializationBenchmarks` and `ValueObjectJsonDeserializationBenchmarks` (in the `Benchmarking` sample project) measure the allocation reduction. These are not unit tests but are useful for validating performance characteristics.

### MessagePack Serialization

```csharp
[Fact]
public void Should_serialize_and_deserialize_with_messagepack()
{
    // Arrange
    var options = MessagePackSerializerOptions.Standard
        .WithResolver(CompositeResolver.Create(
            ThinktectureMessageFormatterResolver.Instance,
            StandardResolver.Instance));

    var value = TestEnum.Item1;

    // Act
    var bytes = MessagePackSerializer.Serialize(value, options);
    var deserialized = MessagePackSerializer.Deserialize<TestEnum>(bytes, options);

    // Assert
    deserialized.Should().Be(value);
}
```

## Testing Framework Integration

### Entity Framework Core

Test value converters and configurations:

```csharp
[Fact]
public async Task Should_convert_value_object_in_ef_core()
{
    // Arrange
    var options = new DbContextOptionsBuilder<TestDbContext>()
        .UseInMemoryDatabase("TestDb")
        .UseThinktectureValueConverters()
        .Options;

    using var context = new TestDbContext(options);

    var entity = new TestEntity { Id = ProductId.Create("PROD-001") };
    context.TestEntities.Add(entity);
    await context.SaveChangesAsync();

    // Act
    var loaded = await context.TestEntities.FirstAsync();

    // Assert
    loaded.Id.Should().Be(entity.Id);
}
```

### ASP.NET Core Model Binding

Test that model binding works correctly:

```csharp
[Fact]
public async Task Should_bind_value_object_from_route()
{
    // Arrange
    var client = _factory.CreateClient();

    // Act
    var response = await client.GetAsync("/api/products/PROD-001");

    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.OK);
}
```

## Testing Parsing and Formatting

### IParsable Tests

```csharp
[Theory]
[InlineData("1", 1)]
[InlineData("42", 42)]
public void Should_parse_from_string(string input, int expectedKey)
{
    // Act
    var result = TestEnum.Parse(input, null);

    // Assert
    result.Key.Should().Be(expectedKey);
}

[Theory]
[InlineData("invalid")]
[InlineData("")]
[InlineData(null)]
public void Should_throw_when_parsing_invalid_string(string input)
{
    // Act
    Action act = () => TestEnum.Parse(input, null);

    // Assert
    act.Should().Throw<FormatException>();
}
```

### ISpanParsable Tests

```csharp
[Theory]
[InlineData("1", 1)]
[InlineData("42", 42)]
public void Should_parse_from_span(string input, int expectedKey)
{
    // Act
    var result = TestEnum.Parse(input.AsSpan(), null);

    // Assert
    result.Key.Should().Be(expectedKey);
}

[Fact]
public void Should_try_parse_from_span()
{
    // Arrange
    var input = "42".AsSpan();

    // Act
    var success = TestEnum.TryParse(input, null, out var result);

    // Assert
    success.Should().BeTrue();
    result.Key.Should().Be(42);
}
```

### Culture-Specific Tests

Test with multiple cultures for decimal and date types:

```csharp
[Theory]
[InlineData("en-US", "3.14")]
[InlineData("de-DE", "3,14")]
[InlineData("fr-FR", "3,14")]
public void Should_parse_decimal_with_culture(string cultureName, string input)
{
    // Arrange
    var culture = CultureInfo.GetCultureInfo(cultureName);

    // Act
    var result = DecimalValue.Parse(input, culture);

    // Assert
    result.Value.Should().BeApproximately(3.14m, 0.01m);
}
```

## Testing Arithmetic Operators

### Overflow/Underflow Tests

Arithmetic operators use **unchecked context** (wrap around on overflow):

```csharp
[Fact]
public void Should_wrap_around_on_overflow()
{
    // Arrange
    var max = IntValue.Create(int.MaxValue);
    var one = IntValue.Create(1);

    // Act
    var result = max + one;

    // Assert
    result.Value.Should().Be(int.MinValue); // Wrapped around
}

[Fact]
public void Should_wrap_around_on_underflow()
{
    // Arrange
    var min = IntValue.Create(int.MinValue);
    var one = IntValue.Create(1);

    // Act
    var result = min - one;

    // Assert
    result.Value.Should().Be(int.MaxValue); // Wrapped around
}
```

## Test Naming Conventions

Use descriptive names following the pattern:

```
Should_[ExpectedBehavior]_when_[Condition]
Should_[ExpectedBehavior]
```

Examples:

- `Should_return_null_when_input_is_null`
- `Should_throw_ArgumentException_when_key_is_invalid`
- `Should_generate_IParsable_implementation`
- `Should_serialize_to_json_correctly`

## Common Testing Pitfalls

1. **Not testing null inputs**: Always test null for reference types
2. **Forgetting edge cases**: Test boundary values (min, max, empty)
3. **Culture-dependent tests**: Use `CultureInfo.InvariantCulture` or test with multiple cultures
4. **Not testing async methods**: Use `async Task` for tests with async code
5. **Overly broad assertions**: Assert specific values, not just "not null"
6. **Testing implementation details**: Test public API behavior, not internal implementation
7. **Flaky tests**: Avoid tests that depend on timing, external resources, or random values

## Continuous Integration

Tests are run automatically on:

- Every commit to any branch
- Pull requests
- Release builds

**All tests must pass** before merging to main branch.
