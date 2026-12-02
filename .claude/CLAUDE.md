# Thinktecture.Runtime.Extensions - AI Assistant Guide

This file is organized in tiers:

- **Tier 1** (this file): Architecture essentials and mandatory policies. Always in context -- no need to load anything else for these.
- **Tier 2** (guides): Task-specific workflows. Load the one guide matching your current task.
- **Tier 3** (reference): Detailed lookup tables. Load only when you need exact specifications.

## Mandatory Pre-Flight Protocol

**Execute these checks BEFORE any codebase exploration or tool calls.** This is not advisory -- these are decision gates.

**Step 1 -- Task routing.** Classify the user's intent against the Tier 2 routing table below. Load the matched guide. You MUST NOT make exploratory tool calls (find_symbol, search_for_pattern, get_symbols_overview) until the guide is loaded. Codebase exploration before guide loading is a protocol violation.

**Step 2 -- Delegation check.** If the user's request involves 3 or more of: design, implementation, testing, review, documentation -- you MUST delegate to subagents via the Task tool. Do not produce an inline plan. Creating a comprehensive inline plan is NOT delegation.

> **WRONG**: User says "I want to add feature X." Agent immediately calls find_symbol to explore.
> **RIGHT**: Agent loads `guides/DESIGN-DISCUSSION.md` first, then explores the codebase following the guide's workflow.

> **WRONG**: User asks for feature + tests + docs. Agent produces a 200-line inline plan.
> **RIGHT**: Agent says "This is a multi-phase task requiring subagents" and spawns the first agent.

---

## Common Commands

- **Build**: `dotnet build`
- **Restore**: `dotnet restore`
- **Test**: `dotnet test`
- **Test (filtered)**: `dotnet test --filter "FullyQualifiedName~MyTestClass"`

### Development Requirements

- .NET 11 SDK. `global.json` requires 11.0.100 with `rollForward: latestMajor`, so the newest installed SDK builds the solution. An older SDK cannot build the solution, because the product projects compile as C# 15 and the test projects target net11.0. Without the .NET 11 SDK every SDK command (restore, build, test, pack) fails with the message "A compatible .NET SDK was not found", also on GitHub Actions.
- C# 15 (as specified in Directory.Build.props) for the product projects and the samples; `Basic.Samples` uses `preview`. Test projects compile with the default language version of each target framework (C# 13 on net9.0, C# 14 on net10.0, C# 15 on net11.0); `CSharp15.Tests` compiles as C# 15 on every target framework.
- Roslyn: the product projects (SourceGenerator, Analyzers, Refactorings) compile against `Microsoft.CodeAnalysis.CSharp.Workspaces` 5.0.0 (`Directory.Packages.props`). The Roslyn test projects load them into 5.12.0 (`test/Directory.Packages.props`), therefore their in-memory test compilations use C# 15. These compilations reference the reference assemblies of .NET 9 on every test target framework (`TestReferenceAssemblies` in `RoslynTests.Shared`) and not the assemblies of the test host. The exceptions are named in "Test Code". Product code must detect C# 15 syntax by text and the language version by its numeric value (`LanguageVersion` 1500 is C# 15), because the `SyntaxKind` members, `LanguageVersion` members and symbol APIs for it do not exist in 5.0.0.
- .NET 9, .NET 10 and .NET 11 runtimes for the tests; `EntityFrameworkCore9.Tests` runs on 9.0 only, `EntityFrameworkCore10.Tests` runs on 10.0 only, and `EntityFrameworkCore11.Tests` runs on 11.0 only.
- IDE: The user primarily works in JetBrains Rider, but all IDE features (refactorings, code fixes) must work in both Rider and Visual Studio

---

## Tier 1: Architecture Essentials

A .NET library providing Smart Enums, Value Objects, and Discriminated Unions via Roslyn Source Generators.

### Type Categories

| Type                 | Attribute                                          | Description                                                                                                      |
|----------------------|----------------------------------------------------|------------------------------------------------------------------------------------------------------------------|
| Keyed Smart Enum     | `[SmartEnum<TKey>]`                                | Type-safe enum with underlying key value (int, string, Guid, custom). Items are `public static readonly` fields. |
| Keyless Smart Enum   | `[SmartEnum]`                                      | Type-safe enum without underlying value. Identified by field reference only.                                     |
| Simple Value Object  | `[ValueObject<TKey>]`                              | Single-value immutable type wrapping one underlying value.                                                       |
| Complex Value Object | `[ComplexValueObject]`                             | Multi-property immutable type.                                                                                   |
| Ad-hoc Union         | `[AdHocUnion<T1, T2, ...>]` or `[AdHocUnion(...)]` | "One of" several types. Up to 5 type parameters. Can be generic via `TypeParamRef1`–`TypeParamRef5` placeholders. |
| Regular Union        | `[RegularUnion]`                                   | Inheritance-based union. Base type `closed` (C# 15) or `abstract`, sealed derived types or closed intermediates. The cases are nested in the union type; a closed union can also have cases outside the union type in the same assembly. |

All types must be declared as `partial`. Source generators produce: factory methods (`Create`, `TryCreate`, `Validate`), equality members, conversion operators, `Switch`/`Map` pattern matching, `IParsable<T>`/`ISpanParsable<T>`, and serialization integration.

A Thinktecture type attribute or `[ObjectFactory<T>]` on a C# 15 `union` declaration (`public partial union Pet(Cat, Dog);`) is error TTRESG083. No generator emits code for a union declaration that carries such an attribute, and the analyzer skips all its other rules for such a type. Product code detects the declaration in two steps (`NamedTypeSymbolExtensions.IsUnionDeclaration`): the type kind must be `Struct`, which is the type kind of a union declaration in Roslyn 5.12.0, and the keyword of a declaration must have the text `union`. A Roslyn version that reports another type kind for a union declaration makes the method return `false` for every union declaration. The analyzer then reports no TTRESG083 and runs its other rules for such a type. The generators then render a containing `union` declaration as `partial struct` or `partial class` instead of `partial union`, which is error CS0261. The tests `CSharp15_TTRESG083_AttributeNotSupportedOnUnionDeclaration` and `CSharp15NestedInUnionSourceGeneratorTests` fail in that case after an update of the Roslyn version of the test projects. A struct or class with `[System.Runtime.CompilerServices.Union]` is not a union declaration. A Thinktecture type that is nested in a `partial union` is supported. `ContainingTypeState.IsUnionDeclaration` (filled by `NamedTypeSymbolExtensions.GetContainingTypes` through `IsUnionDeclaration`) makes all generators render the container as `partial union`.

A value object class, an ad-hoc union class, or a Smart Enum without derived types that is declared `abstract` or `closed` (C# 15) is error TTRESG084, because the generators declare these types as `sealed`. The analyzer decides by `ISymbol.IsAbstract`, which is true for both modifiers, and reads the modifier token only for the location and the message (`NamedTypeSymbolExtensions.FindAbstractOrClosedModifier`, text comparison for `closed`). A Smart Enum with derived types, the base type of a regular union, and a class with only `[ObjectFactory<T>]` may carry either modifier. For a regular union, `abstract` is warning TTRESG111 when closed types are supported.

### Type Details

**Keyed Smart Enums** (`[SmartEnum<TKey>]`):

- Items are `public static readonly` fields. No on-demand creation.
- Interface implementations depend on key type capabilities: `IParsable<T>`, `ISpanParsable<T>`, `IComparable<T>`, `IFormattable`
- Span-based JSON deserialization (string keys): automatic, opt out via `DisableSpanBasedJsonConversion = true`
- Inheritance: derived classes must be nested inner classes; first-level must be `private` (TTRESG014), deeper-level must be `public` (TTRESG015); prefer `sealed` unless further derived. The source generator auto-seals only the **top-level** enum's generated `partial` part when it has no derived types (so the root never needs a manual `sealed`); it does **not** seal the inner derived classes (they aren't `partial`). Each leaf derived item must be `sealed` by the user — enforced by TTRESG037, which is an **Error** (with a code-fix), not a warning.

**Keyless Smart Enums** (`[SmartEnum]`):

- No key, no lookup by value. Identified solely by field reference.

### Smart Enum Design Patterns

**Core principle**: Store per-item data in instance fields/properties, not in conditional logic (`if`/`switch` on `this`). Each item should carry its own data — this is the primary advantage over plain enums.

**Anti-patterns** (never generate these):

- `if (this == X) ... else if (this == Y)` or `switch` on `this` in instance methods — defeats the purpose of Smart Enums
- Directly referencing other Smart Enum items in constructors without `Lazy<T>` — fails due to static field initialization order

**Recommended patterns**:

- Per-item data: pass values as constructor parameters, store in fields (see `ShippingMethod` example in docs)
- Inter-item references (e.g., state transitions): use `Lazy<T>` to defer resolution (see `OrderStatus` example in docs)

**Simple Value Objects** (`[ValueObject<TKey>]`):

- String keys MUST specify `[KeyMemberEqualityComparer<...>]`
- Validation: prefer `ValidateFactoryArguments` over `ValidateConstructorArguments`
- Zero-allocation JSON: opt-in via `[ObjectFactory<ReadOnlySpan<char>>(UseForSerialization = SerializationFrameworks.SystemTextJson)]`

**Complex Value Objects** (`[ComplexValueObject]`):

- Use `[IgnoreMember]` to exclude properties. Use `[MemberEqualityComparer<...>]` for custom equality.

**Ad-hoc Unions** (`[AdHocUnion<T1, T2>]` or `[AdHocUnion(...)]`):

- Generic unions: use `TypeParamRef1`–`TypeParamRef5` placeholders (in namespace `Thinktecture`) to reference the union's own type parameters. E.g., `[AdHocUnion<TypeParamRef1, string>] public partial struct Result<T>`. Nested usage supported (e.g., `List<TypeParamRef1>`). For type parameter members: no implicit/explicit conversion operators are generated, factory methods instead. The declaration would be legal C#, but the operator's behavior depends on the instantiation (`T` = another member's type → CS0457 at use sites; `T` = interface → conversion from interface-typed expressions never applies; `T` = `object` → to-value operator is bypassed), which is undecidable at generation time. Users who control the instantiations can hand-write the operator in the partial type, delegating to the generated factory method (documented in Discriminated-Unions-Customization).
- Factory methods: when any member triggers factory method generation (type parameter, interface, `System.Object`, or duplicate type), factory methods (`Create{MemberName}`) are generated for **all** members — not just the triggering ones. Constructors retain their configured access modifier; conversion operators are still generated for eligible members. Use `FactoryMethodGeneration` to override: `None` suppresses all factory methods (even for type parameters/duplicates), `Always` generates for all members unconditionally.
- `allows ref struct` is **not supported** on ad-hoc union type parameters (TTRESG073). Ref structs cannot be boxed, which conflicts with equality, `Value` property, and Switch/Map delegate patterns.
- Stateless types (`TXIsStateless = true`): store only discriminator, not instance. Prefer structs.
- Backing fields: with 2+ distinct non-stateless reference types, reference types auto-share a single `object? _obj` field (value types keep typed fields). `UseSingleBackingField = true` forces all types (including value types, with boxing) into `_obj`. `SingleBackingFieldType = typeof(TBase)` additionally types `_obj` and `Value` as `TBase` (implies `UseSingleBackingField = true`). With `UseSingleBackingField` (with or without `SingleBackingFieldType`), stateless struct members use a `private static readonly` cached boxed default to avoid per-instance allocation. Two predicates keep this consistent: `HasCachedBoxedDefault` is the per-member storage/read predicate (it drives the constructor assignment and the collapsed `Value` getter, and a duplicated stateless struct member shares the storage of the first cached-boxed member of its type group), while `DeclaresCachedBoxedDefaultField` additionally gates the `private static readonly` field declaration: the first member of a type group whose `HasCachedBoxedDefault` holds declares it, so a stateful-first mixed group declares it at the later stateless member. Duplicate member types may mix stateless and stateful members: the typed backing field is declared by the first non-stateless member of the type group (`DeclaresTypedStorage`, also the representative filter for the shared-`_obj` decision), and the shared indexed constructor branches on the discriminator index when the group mixes stateless and stateful members. Supports `TypeParamRef1`–`TypeParamRef5` placeholders for generic unions. When every member reads the shared field, the generated `Value` reads it directly instead of switching on the discriminator; struct unions keep the check that makes `default(TUnion).Value` throw. A stateless member reads the shared field only when its `default(T)` matches what the field holds, so a stateless struct member in a union without `UseSingleBackingField`, and a stateless type parameter that is not constrained to a reference type, keep their `default(T)` switch arm. A union whose members are all stateless reference types declares no `_obj` field at all.
- The generic `[Union<T1, T2>]` to `[Union<T1, ..., T5>]` also mark an ad hoc union and generate the same code. The generic `AdHocUnionAttribute<T1, ...>` is the recommended attribute. Generator, analyzer and refactoring accept both through `IsAdHocUnionAttribute`; a `UnionAttribute<T1, ...>` and an `AdHocUnionAttribute` on one type are error TTRESG063 (existing check in `AttributeInfo.TryCreate`). The analyzer reports TTRESG1002 (Info) on `[Union<T1, ...>]`. The code fixes "Replace with 'AdHocUnion'" and "Replace with 'RegularUnion'" share one equivalence key, so that one fix-all replaces both kinds. `UnionAttribute<T1, ...>` and `AdHocUnionAttribute<T1, ...>` have the same settings: a new per-member setting goes to both and to the non-generic `AdHocUnionAttribute`; a setting on `UnionAttributeBase` reaches all of them.
- C# 15 union attribute: the generator adds `[global::System.Runtime.CompilerServices.UnionAttribute]` to the generated part of an ad-hoc union, because the generated code has the public constructors and the public `object Value` that the compiler requires of a union type. The transform (`AdHocUnionSourceGenerator.GetSourceGenContextOrNull`) decides and stores the result in `AdHocUnionSourceGenState.EmitCompilerUnionAttribute`; `AdHocUnionCodeGenerator.GenerateUnion` only reads it. The attribute is emitted when four conditions hold: the user wrote no such attribute, `SkipCSharpUnion` is not `true`, `CompilationExtensions.SupportsUnionTypes` is `true`, and the configuration has no obstacle. `SupportsUnionTypes` runs the four checks of `SupportsClosedTypes` (see "Regular Unions") with the keyword text `union` and the type `System.Runtime.CompilerServices.UnionAttribute`. Both methods call the private helper `SupportsFeature`, and a polyfill of the attribute counts.
- Obstacles of a C# 15 union: `AdHocUnionSourceGenerator.FindCSharpUnionObstacles` computes them once for the emission and for the diagnostic. It checks the six requirement rules of TTRESG085 itself and appends the list of `FindCSharpUnionSemanticDifferences` (see "Different semantics of a written C# 15 union attribute"). A comment names each check (for example `DuplicateMemberType`), and the generator tests and `CSharpUnionObstacleRows` use the same name as key. The obstacles are a non-public `ConstructorAccessModifier`, `ValueMemberName` other than `Value`, a non-public `ValueMemberAccessModifier`, `SingleBackingFieldType`, a duplicated member type, a stateless member of a reference type, `ConversionFromValue` other than `Implicit`, a user-written public constructor with one parameter (`RefKind` `None` or `In`), a user member `HasValue` or `TryGetValue` that the compiler reads, a union member provider (`NamedTypeSymbolExtensions.HasUnionMemberProvider`), a stateless `Nullable<T>` member, and a stateless member of a type parameter whose constraints make it neither a reference type nor a value type (`IsReferenceType` and `IsValueType` are `false`). The compiler reads only these shapes: a public instance property `HasValue` of type `bool`, and a public, non-static, non-generic method `TryGetValue` that returns `bool` and has exactly one `out` parameter of any type. Such a member is an obstacle when the type declares or inherits it, also from metadata. A member with one of these names and another shape is no obstacle. With a union member provider, the list of `FindCSharpUnionSemanticDifferences` contains only the provider and the stateless members, because the compiler then takes all other members from the provider. With an obstacle the generator emits no attribute and reports error TTRESG086 (`DiagnosticsDescriptors.AdHocUnionNotCompatibleWithCSharpUnion`) at the type identifier: one diagnostic per type that lists all obstacles. The descriptor has `WellKnownDiagnosticTags.NotConfigurable`, therefore `NoWarn`, `.editorconfig` and `#pragma` do not affect it, and `SkipCSharpUnion = true` is the only opt-out. The rest of the type is generated in the same way as without the attribute. The code fix "Set 'SkipCSharpUnion = true'" (`ThinktectureRuntimeExtensionsCodeFixProvider`, with fix-all) and the code refactoring `SkipCSharpUnionRefactoringProvider` with the same title both call `AttributeSyntaxExtensions.WithSkipCSharpUnion`. The refactoring has no copy of the obstacle rules. It is offered on the ad hoc union attribute and on the type identifier when `SkipCSharpUnion` is not `true`, `SupportsUnionTypes` is `true`, and the type carries no union attribute in the compilation. The compilation of a refactoring contains the generated code, and the generator emits the attribute exactly when no obstacle exists.
- User-written C# 15 union attribute: a user can write `[System.Runtime.CompilerServices.Union]` on an ad-hoc union. The generator then emits no attribute and reports no TTRESG086. The generator and the analyzer detect the attribute by name (`TypeSymbolExtensions.IsCompilerUnionAttribute`). The analyzer reports TTRESG085 for a written attribute and a configuration that does not fit: a non-public `ConstructorAccessModifier`, `ValueMemberName` other than `Value`, a non-public `ValueMemberAccessModifier`, `SingleBackingFieldType`, a duplicated member type, a stateless reference-type member, `SkipCSharpUnion = true`, and the attribute on a Smart Enum, a Value Object or a regular union. Not reported: a union that implements a public nested interface `IUnionMembers` (the stateless rule still applies), and a renamed value property together with a user-declared `Value`. The generator reports the configurations with different semantics (`ConversionFromValue`, a public constructor with one parameter, `HasValue`, `TryGetValue`, a union member provider, a stateless `Nullable<T>` member, a stateless type parameter member) as warning TTRESG112 (see the next bullet). For a type with the attribute, the compiler tests the content in patterns (`x is null` reads `HasValue`, or `Value` when the type has no `HasValue`) and takes the null state of `Value` from the member types.
- Different semantics of a written C# 15 union attribute: `AdHocUnionSourceGenerator.FindCSharpUnionSemanticDifferences` lists the configurations of an ad-hoc union with a written attribute that compile, but that the C# compiler treats differently from the generated members. A comment names each difference (for example `ConversionFromValue`), and the generator tests use the same name as key. The differences are: `ConversionFromValue` other than `Implicit` (the compiler adds an implicit conversion from every case type), a user-written public constructor with one parameter (`RefKind` `None` or `In`, also `params`), a user member `HasValue` or `TryGetValue` that the compiler reads, a union member provider (`NamedTypeSymbolExtensions.HasUnionMemberProvider`), a stateless `Nullable<T>` member, and a stateless member of a type parameter whose constraints make it neither a reference type nor a value type (`IsReferenceType` and `IsValueType` are `false`). The compiler reads only these shapes: a public instance property `HasValue` of type `bool`, and a public, non-static, non-generic method `TryGetValue` that returns `bool` and has exactly one `out` parameter of any type. Such a member counts when the type declares or inherits it, also from metadata. With a union member provider only the provider and the stateless members are listed, because the compiler then takes the case types, the creation members and the members for patterns from the provider (measured with the C# 15 compiler). The generator reports warning TTRESG112 (`DiagnosticsDescriptors.AdHocUnionBehavesDifferentlyAsCSharpUnion`) at the type identifier: one diagnostic per type that lists all differences. The warning is configurable and does not depend on the language version, because the attribute is stored in metadata, and a project that compiles as C# 15 applies the C# union semantics when it uses the union. The generator reports it and not the analyzer, because the compilation of a generator contains no generated members, so every constructor and member that it finds is written by the user. A user who wants the behavior of the C# union suppresses TTRESG112. `FindCSharpUnionObstacles` appends the same list for TTRESG086. A type gets TTRESG112 only with a written attribute and TTRESG086 only without one, so the two diagnostics never occur together for one type.
- Non-boxing access of a C# 15 union: for an ad-hoc union with `[System.Runtime.CompilerServices.Union]`, written by the user or emitted by the generator, the generator adds `public bool HasValue` and index-based methods `public bool TryGetValue(out T value)`. Both carry `[EditorBrowsable(EditorBrowsableState.Never)]`. The compiler calls them in patterns instead of `Value`, so that a value type is not boxed. Both describe the value and not the member: `HasValue` must equal `Value is not null`, and `TryGetValue(out T)` must equal `Value is T`; a member that holds `null` gives `false`. The transform decides (`AdHocUnionSourceGenState.GenerateHasValue`, `AdHocUnionMemberTypeState.GenerateTryGetValue`), the code generator only reads (`GenerateNonBoxingAccessMembers`). A member gets `TryGetValue` only when no other member can hold a value of its type (`CanBeValueOfOtherMember`: `ClassifyConversion` between the member types is an identity, reference, boxing or unboxing conversion; `Nullable<T>` counts as `T`). A union in which a member type is or contains a type parameter gets no `TryGetValue`, because the conversion rules do not describe what a type parameter is at run time; never replace this exclusion by a conversion check. A stateless reference type and a stateless `Nullable<T>` get none either, because their value is `null`. A `Nullable<T>` member gets `TryGetValue(out T)`. A member named `HasValue` or `TryGetValue` that the type declares or inherits (`DeclaresOrInheritsMember`), or a value property with that name (`ValueMemberName`), or a union type with that name, suppresses the generated `HasValue`, or all generated `TryGetValue` methods. With a written attribute, such a member with the shape that the compiler reads is warning TTRESG112. Without a written attribute, such a member with the shape that the compiler reads is an obstacle (TTRESG086), and a member with another shape only suppresses the generated member. `Value` throws for `default(struct)`; `HasValue` and `TryGetValue` return `false`.

**Regular Unions** (`[RegularUnion]`):

- The generated part declares the union type `closed` (C# 15 with `IsClosedTypeAttribute`) or `abstract`; derived types are sealed or closed intermediates. Conversion operators + Switch/Map.
- Header rule: the generated part emits no modifier when the user's declarations are `abstract` or `closed` (`RegularUnionSourceGenState.IsAbstract`, taken from `ITypeSymbol.IsAbstract`, which is `true` for a closed type), because `closed` together with `abstract` is CS9384. Otherwise it emits `closed` when `RegularUnionSourceGenState.IsClosedSupported` is `true`, and `abstract` when it is `false`. This rule applies to every type with the attribute, also to a nested union type. An intermediate type without the attribute has no generated part and keeps its declaration.
- `IsClosedSupported` comes from `CompilationExtensions.SupportsClosedTypes` (`Roslyn.Sources`, shared by the generator and the analyzer). It is `true` only when all four checks pass: the numeric `LanguageVersion` is at least 1500; `SyntaxFacts.GetContextualKeywordKind("closed")` knows the keyword (`Preview` passes the version check with every compiler); `System.Runtime.CompilerServices.IsClosedTypeAttribute` is accessible; and the attribute has an accessible parameterless constructor. A wrong `true` is a compile error in generated code, so none of the checks may be removed. The generator emits no polyfill of the attribute.
- A user-written `abstract` on a regular union type with a generated part is warning TTRESG111 when `SupportsClosedTypes` is `true`. The type then stays abstract and is not closed. The code fix "Replace 'abstract' with 'closed'" replaces the text of the `abstract` token and changes nothing else; it supports fix-all. There is no setting to opt out: the opt-out is `abstract` together with a suppression of TTRESG111. Other source generators and analyzers (for example System.Text.Json source generation) see only the modifier of the user's declarations and never the generated part. Therefore the fix writes `closed` and does not remove the modifier.
- Nested union types in `Switch`/`Map`: `RegularUnionTypeMemberState.IsAbstractByGeneratedPart` is `true` for a nested type with a regular union attribute that the user did not declare `abstract` or `closed`, when it has derived inner types, or when it is a closed union and another case of the outer union derives from it without being nested in it; `RegularUnionTypeMemberState.IsAbstract` keeps the user's declarations. Such a type has no `case` of its own, unless the overload stops at it (`StopAt`, then no subtype of it is in the member list). The full overloads (`Switch`, `Map`) have no parameter for it. The partial overloads (`SwitchPartially`, `MapPartially`) keep its parameter as the fallback for its cases without a handler. These rules do not depend on the language version, except the second condition of `IsAbstractByGeneratedPart`, which applies only to a closed union, because only a closed union can have cases outside a nested union type. A union whose cases are all nested therefore has the same signatures in every project. A full `Map` is generated only for the first member list with a given number of cases, and a `MapPartially` only for the first member list with a given number of members, because overloads with the same parameter count have the same signature (CS0111).
- With a closed union the compiler checks a `switch` expression over the union without `_` (warning CS8509); a `switch` statement is not checked. `Switch`/`Map` stay the recommended default.
- Fixed terms (helpers in `NamedTypeSymbolExtensions`, `Roslyn.Sources`; the generator and both analyzers use only these): a closed union is `type.IsClosedRegularUnion(compilation.SupportsClosedTypes(), ct)`, which is `true` for a type with a regular union attribute that a declaration declares `closed` (`IsDeclaredClosed`), or that no declaration declares `abstract` or `closed` while `SupportsClosedTypes` is `true`. The decision does not ask whether a generated part exists. `HasRegularUnionAttribute` checks the attribute. An outside case is a class that derives from the union and for which `IsNestedIn(union)` (any depth, original definitions) is `false`. A generic union is `union.IsGenericType`, a generic outside case is `case.IsGenericType` (this includes a class nested in a generic type), a nested case is generic when its `Arity` is not 0, and a file-local case is `IsFileLocalOrNestedInFileLocalType()`. A closed intermediate is `type.IsDeclaredClosed(ct) || (type.IsClosedRegularUnion(supportsClosedTypes, ct) && type.FindDerivedInnerTypes().Count > 0)` (`ThinktectureRuntimeExtensionsAnalyzer.IsClosedIntermediate`): a type with a regular union attribute and no modifier is closed only through its generated part, and a type without any case gets no part, so it keeps TTRESG054 and TTRESG055. A type with outside cases only is closed through its generated part, which `IsDeclaredClosed` reads; in a compilation without the source generator it gets TTRESG054 or TTRESG055.
- Constructors: for a closed union the analyzer reports no TTRESG009 and no TTRESG043 (`ValidateRegularUnion`); every accessibility and a primary constructor are allowed, for example `partial record Shape(string Name)`. A union that is not closed keeps private constructors only and no primary constructor. A closed intermediate gets no TTRESG054 and no TTRESG055, also as a record. An intermediate that is not closed keeps both rules, because `closed` is not inherited and another assembly can derive from an intermediate that is neither closed nor sealed and has an accessible constructor; its subtypes must therefore be nested in it. When the user declares no constructor, the generator emits a parameterless constructor: `private` when all cases are nested, and `private protected` when `RegularUnionSourceGenState.HasOutsideCases` is `true`, because an outside case cannot call a private constructor.
- Discovery of outside cases runs for closed, non-generic unions only, in three stages. Stage 1: `RegularUnionSyntaxTreeSummary.Create` builds one equatable summary per syntax tree (`CompilationProvider.SelectMany(SyntaxTrees).Select(...)`, tracking name `RegularUnionSourceGenerator.TREE_SUMMARY_TRACKING_NAME`) from syntax only, without a `SemanticModel`: every class and record with a base list (metadata name, simple name, rightmost identifier of the first base-list entry, file-local flag) and every alias directive (`using A = X;`, `global using A = X;`). After an edit only the summary of the edited tree is created again; a test checks this with the tracking name. Stage 1 is registered once and shared by the pipelines of `[RegularUnion]` and `[Union]`. Stage 2: `RegularUnionCaseDiscovery.FindCandidates` computes a fixed point over names, seeded by the `RegularUnionDiscoverySeed` of each closed, non-generic union (key, simple name, simple names of all nested derived types). The transform creates the seed before it decides whether a part exists, so a union without nested cases is seeded too. Over-approximation is harmless. Stage 3: `RegularUnionCaseDiscovery.FindOutsideCases` confirms the candidates with the compilation. It resolves a candidate with `compilation.Assembly.GetTypeByMetadataName`, because only the source assembly can declare a case, so the lookup is limited to it, and a file-local candidate through its syntax tree and `GetDeclaredSymbol`, because the metadata name of a file-local type contains a checksum of the file path. Then it walks the base chain and compares `OriginalDefinition`.
- Join by key: both attribute pipelines return an `AttributeTransformResult` with the key `ToFullyQualifiedDisplayString()` of the union. Stage 3 builds a `DiscoveryResult` with the complete state for each union with a confirmed outside case, and `WithoutDiscoveredUnions` drops the result of the attribute pipeline for these keys. The comparers `DiscoveryResultsComparer` and `KeysComparer` keep the following steps cached, because stage 3 runs on every edit. A union without outside cases keeps the state and the output of the attribute pipeline, so its generated code is byte-identical. The state of a union with outside cases is built in `CreateSourceGenContext` from all cases together, because the uniqueness of single-argument constructors (`GetSingleArgumentConstructors`, otherwise CS0557) and `IsAbstractByGeneratedPart` need all cases.
- Order of the cases: the nested cases in the order of `FindDerivedInnerTypes`, then the outside cases sorted ordinally by `ToFullyQualifiedDisplayString()`. This list is the `TypeMembers` list of the generated metadata. `RegularUnionCodeGenerator.OrderTypeMembers` and the following `Reverse` derive the `Switch`/`Map` parameter order from it without change: deeper inheritance levels come before the direct cases, and the order within a level is reversed from the second level on.
- Parameter names: `RegularUnionTypeMemberState.UnionPrefixLength` is the number of containing types of the union plus 1 when the case `IsNestedIn(union)`, otherwise 0. With `NestedUnionParameterNames = Default`, the name is built from the containing types of the case after this prefix plus the type name, so `Errors.NotFound` gives `errorsNotFound` and `B.NotFound` for the union `A.Result` gives `bNotFound`. The namespace is never part of the name.
- No part: the generator emits no part for a union without any case, for a union with a generic case (nested or outside) or a file-local outside case, and for a union with TTRESG089. The analyzer reports TTRESG053 and TTRESG088 for such cases, and the coverage analyzer reports no TTRESG090 in addition.
- Reporters of the rules for outside cases: TTRESG087 (outside case of a generic closed union) and TTRESG088 (file-local case of a closed union) come from `ThinktectureRuntimeExtensionsAnalyzer`. TTRESG089 (two cases with the same parameter name in one generated signature) comes from the source generator: `RegularUnionCodeGenerator.FindDuplicateParameterName` reads the same decision per member list as `GenerateUnion`, so names that never meet in one emitted signature do not count. TTRESG089 also applies to unions that are not closed, where it replaces CS0100 in the generated code. TTRESG090 comes only from `ThinktectureRuntimeExtensionsRegularUnionCoverageAnalyzer`.
- Per-class check: `ThinktectureRuntimeExtensionsAnalyzer.CheckRegularUnionsInBaseChain` runs for every class, collects the regular unions of the current compilation in its base chain, and checks the class as an outside case of each closed union: TTRESG087, TTRESG088, TTRESG053, TTRESG054 and TTRESG055 (unless it is a closed intermediate), and TTRESG056 with the effective accessibility (the lowest declared accessibility of the type and its containing types, for the case and for the union). Each id is reported at most once per class. A class that is nested in a union of its chain gets TTRESG053 to TTRESG056 from `ValidateUnionDerivedTypes` of that union. No compilation-wide state is used.
- TTRESG090 (safety net): `ThinktectureRuntimeExtensionsRegularUnionCoverageAnalyzer` checks every class that is neither abstract nor closed against every regular union in its base chain that is declared in the current compilation. It reads the emitted case list: the initializer of the explicit property `global::Thinktecture.Internal.IMetadataOwner.Metadata` of the union, every `TypeOfExpressionSyntax.Type.ToString()`, compared with `ToFullyQualifiedDisplayString()` of the class. Therefore the text of the emitted `typeof` entries (`typeof(global::N.Union.Case)`) must not change. Without an emitted case list, the class is covered when the union is closed or the class is nested in it. So the analyzer reports every class that a generated case list misses, for example a class that another source generator emits, and an outside class of a union that is not closed and has no part. It skips an outside class in user code of a generic closed union, because TTRESG087 reports it; such a class in generated code is reported with TTRESG090.
- The non-generic `[Union]` also marks a regular union and generates the same code. `[RegularUnion]` is the recommended attribute, because on .NET 11 an unqualified `[Union]` is ambiguous (CS0104) in a file that imports `Thinktecture` and `System.Runtime.CompilerServices`. Generator, analyzer and refactoring accept both attributes through `IsRegularUnionAttribute`; both attributes on one type are error TTRESG066. The analyzer reports TTRESG1002 (Info) on `[Union]` and offers the code fix "Replace with 'RegularUnion'". TTRESG1002 also serves the generic `UnionAttribute<T1, ...>` of ad hoc unions (see "Ad-hoc Unions"). `UnionAttribute` and `RegularUnionAttribute` have the same settings: a new setting goes to both.

### Setting Interdependencies

Several attribute settings cascade to other settings. The AI assistant must account for these when discussing or generating configuration:

- **`SkipFactoryMethods = true`** (Value Objects): Forces `SkipIParsable`, `SkipISpanParsable` to `true`; arithmetic operators to `None`; suppresses `TypeConverter`, `IObjectFactory<T>`, conversion operator from key type, and serialization converters (unless `[ObjectFactory<T>]` with `UseForSerialization` is present)
- **`SkipIParsable = true`**: Forces `SkipISpanParsable = true` (`ISpanParsable<T>` inherits from `IParsable<T>`)
- **`SkipEqualityComparison = true`**: Forces `ComparisonOperators` and `EqualityComparisonOperators` to `None`
- **`EqualityComparisonOperators = None`**: Forces `ComparisonOperators` to `None` in generated code (enforced by the generator settings, not the attribute getter — circular dependency prevents getter enforcement)
- **`ComparisonOperators` > `EqualityComparisonOperators`**: `EqualityComparisonOperators` is coerced upward to match
- **`EmptyStringInFactoryMethodsYieldsNull = true`**: Forces `NullInFactoryMethodsYieldsNull = true`
- **`TXIsStateless = true`** (Unions): Automatically sets `TXIsNullableReferenceType = true` for reference types
- **Stateless type parameter member** (Ad-hoc Unions): A stateless member that is a type parameter and is not constrained to a value type is annotated as `T?`. The transform annotates the member type (`AdHocUnionSourceGenerator.GetSourceGenContextOrNull`): a type parameter with a reference type constraint by the rule for reference types, and a type parameter without a `struct`, `unmanaged` or reference type constraint (`IsValueType` and `IsReferenceType` are `false`) by its own condition. `As{Member}` returns `T?`, the constructor parameter and the delegate parameters of `Switch`/`SwitchPartially` are `T?`, and `Value` is nullable. For a value type argument `T?` is `T`. A stateless type parameter with a `struct` or `unmanaged` constraint (`IsValueType` is `true`) is not annotated, and `Value` stays non-nullable.
- **`UseSingleBackingField = true`** (Ad-hoc Unions): Forces all member types into a single `object? _obj` backing field. Without this setting, the generator already auto-merges reference types into `_obj` when there are 2+ distinct non-stateless reference types; this setting additionally forces value types into `_obj` (causing boxing)
- **`SingleBackingFieldType` set** (Ad-hoc Unions): Forces `UseSingleBackingField = true`. `typeof(object)` is normalized to "not set" but still triggers the cascade. Backing field and `Value` are typed as the specified base type instead of `object`. Stateless struct members are stored via a `private static readonly` cached boxed default (this applies to every `UseSingleBackingField` union, not only typed ones); stateless reference types leave `_obj` null, provided the union declares the field at all (a union whose members are all stateless reference types declares no `_obj` field -- see the backing-fields bullet). For struct unions, `Value` throws `InvalidOperationException` on `default(TUnion)` (discriminator check on every access), matching `AsTx`/`Switch`/`Map`. Conflict with explicit `UseSingleBackingField = false` produces TTRESG075
- **`ConstructorAccessModifier`** (Ad-hoc Unions): Controls accessibility of the constructors and the factory methods. It does **not** control the conversion operators, because C# requires user-defined operators to be `public`. To restrict creation to custom factory methods, also set `ConversionFromValue = ConversionOperatorsGeneration.None`. (Regular unions do not read this setting at all.)
- **`SkipCSharpUnion = true`** (Ad-hoc Unions): The generator emits no `[System.Runtime.CompilerServices.UnionAttribute]`, generates no `HasValue` and no `TryGetValue`, and reports no TTRESG086. In a compilation with C# 15 union support, the settings `ConstructorAccessModifier` other than `Public`, `ConversionFromValue` other than `Implicit`, `ValueMemberName` other than `Value`, `ValueMemberAccessModifier` other than `Public`, `SingleBackingFieldType`, and `TXIsStateless = true` for a reference type, a `Nullable<T>` or a type parameter that is not constrained to a value type need `SkipCSharpUnion = true` (TTRESG086). Together with a user-written union attribute it is error TTRESG085.
- **`FactoryMethodGeneration`** (Ad-hoc Unions): `None` suppresses all factory methods — including for type parameters and duplicates (user must provide custom creation methods). `Always` generates factory methods for all members even without triggers. `Default` auto-detects based on trigger conditions (type parameter, interface, `System.Object`, duplicate type) and generates for all members when any trigger is present

### What Gets Generated

All types: equality members (`Equals`, `GetHashCode`, `==`, `!=`), `Switch`/`Map` pattern matching.

Additionally per type:

- **Keyed Smart Enums / Value Objects**: factory methods (`Create`, `TryCreate`, `Validate`), conversion operators, `IParsable<T>`/`ISpanParsable<T>`, serializer integration
- **Complex Value Objects**: factory methods, validation
- **Ad-hoc Unions**: constructors, implicit/explicit conversion operators, `IsT1`/`AsT1` properties, factory methods (`Create{MemberName}`) when triggered or forced via `FactoryMethodGeneration`, `[System.Runtime.CompilerServices.UnionAttribute]` in a compilation with C# 15 union support when the user did not write it, `SkipCSharpUnion` is not `true`, and the configuration has no obstacle (otherwise TTRESG086), `HasValue`/`TryGetValue` when the type has `[System.Runtime.CompilerServices.Union]`
- **Regular Unions**: implicit/explicit conversion operators from derived types

### Framework Integration Quick Reference

- **Serialization** (System.Text.Json, MessagePack, Newtonsoft.Json): Reference integration package for auto-generation. String-based Smart Enums use zero-allocation span-based JSON by default.
- **Entity Framework Core**: Version-specific packages (9/10/11). Registration levels: `DbContextOptionsBuilder.UseThinktectureValueConverters()` (recommended), `ModelBuilder.AddThinktectureValueConverters()`, `EntityTypeBuilder.AddThinktectureValueConverters()`, `PropertyBuilder.HasThinktectureValueConverter()`.
- **ASP.NET Core**: Model binding via auto-generated `IParsable<T>`. Custom parsing via `[ObjectFactory<string>]`.
- **Swashbuckle/OpenAPI**: Schema and operation filters for proper documentation.

### Source Generator Pipeline

```
SyntaxProvider (filter by attribute via ForAttributeWithMetadataName)
  → Transform (extract semantic info from ISymbol into state object)
  → State Object (lightweight, IEquatable<T>, no ISymbol references)
  → Code Generator Factory (selects appropriate generator)
  → Code Generator (produces C# via StringBuilder)
```

### Generator Quick Reference

| Generator                      | State Object                                                                     | Key Code Generators                                                |
|--------------------------------|----------------------------------------------------------------------------------|--------------------------------------------------------------------|
| `SmartEnumSourceGenerator`     | `SmartEnumSourceGeneratorState`                                                  | `SmartEnumCodeGenerator`, `KeyedJsonCodeGenerator`                 |
| `ValueObjectSourceGenerator`   | `KeyedValueObjectSourceGeneratorState`, `ComplexValueObjectSourceGeneratorState` | `KeyedValueObjectCodeGenerator`, `ComplexValueObjectCodeGenerator` |
| `AdHocUnionSourceGenerator`    | `AdHocUnionSourceGenState`                                                       | `AdHocUnionCodeGenerator`                                          |
| `RegularUnionSourceGenerator`  | `RegularUnionSourceGenState`                                                     | `RegularUnionCodeGenerator`                                        |
| `ObjectFactorySourceGenerator` | `ObjectFactorySourceGeneratorState`                                              | `ObjectFactoryCodeGenerator`                                       |
| `AnnotationsSourceGenerator`   | —                                                                                | JetBrains annotations                                              |

### Analyzers & Refactorings

1. `ThinktectureRuntimeExtensionsAnalyzer` -- diagnostic rules (`TTRESG` prefix) for correct usage (the full set of rules is documented in `docs/Analyzer-Diagnostics.md`; some are reported by the source generators rather than the analyzer, one, internal API usage, by the separate `ThinktectureRuntimeExtensionsInternalUsageAnalyzer`, and one, TTRESG090, by the separate `ThinktectureRuntimeExtensionsRegularUnionCoverageAnalyzer`)
2. `ThinktectureRuntimeExtensionsInternalUsageAnalyzer` -- Prevents external use of internal APIs
3. `ThinktectureRuntimeExtensionsRegularUnionCoverageAnalyzer` -- TTRESG090, the safety net of regular unions: reports a class that derives from a regular union of the current compilation but is missing from the generated case list (see "TTRESG090" under "Regular Unions"). It is the only analyzer with `GeneratedCodeAnalysisFlags.Analyze` (see "Analyzer Code")
4. `SwitchMapCompletionRefactoringProvider` -- IDE refactoring (light bulb action) that auto-generates arguments for `Switch`/`Map`/`SwitchPartially`/`MapPartially` method calls on Smart Enums and Unions
5. `SkipCSharpUnionRefactoringProvider` -- IDE refactoring "Set 'SkipCSharpUnion = true'" on the attribute and on the type identifier of an ad hoc union that is no C# union in a compilation with C# 15 union support (see "Obstacles of a C# 15 union" under "Ad-hoc Unions")

### Runtime Metadata

Generated types implement `IMetadataOwner`. At runtime, `MetadataLookup` (in `Thinktecture.Internal`) discovers and caches metadata for serialization, model binding, and type conversion. **Object factories (`[ObjectFactory<T>]`) have priority over key-based metadata** when both exist.

### Common Bug Patterns

| Pattern                                                                                                                                                    | Where to Look                                                                                                                            |
|------------------------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------|
| State equality staleness -- `Equals`/`GetHashCode` not updated after adding new field                                                                      | State object classes                                                                                                                     |
| Attribute property not extracted -- new property added but not read                                                                                        | `AttributeDataExtensions`, settings classes                                                                                              |
| Nullable warning in generated code -- a new emission site passes a value that can be `null` to a non-nullable target, or names an annotated type where the annotation is not allowed | `AdHocUnionCodeGenerator`; the build of `Tests.Shared` fails, because the project treats nullable warnings as errors |
| Object factory priority -- factory overrides key-based metadata unexpectedly                                                                               | `MetadataLookup.FindMetadataForConversion`                                                                                               |
| Pattern on a C# 15 union type -- `x is null` on an ad-hoc union with `[System.Runtime.CompilerServices.Union]`, or on a `Nullable<T>` of such a struct union, tests the content, not the reference | Code generators (null checks on the generated type, `AppendNullCheckPrefix`/`AppendNullCheckSuffix`) |
| Non-boxing access of a C# 15 union -- `TryGetValue` disagrees with `Value is T`, or a generated `HasValue`/`TryGetValue` clashes with a member of the user | Ad-hoc union transform (`CanBeValueOfOtherMember`, `DeclaresOrInheritsMember`), `AdHocUnionCodeGenerator.GenerateNonBoxingAccessMembers` |
| Generator and analyzer disagree about a regular union -- the generator and the analyzers decide "closed union", "outside case", "generic" or "file-local" differently. A case is then missing from the generated code without an error, TTRESG090 or another error is reported for a valid case, or TTRESG090 is reported together with the rule that replaces it | `NamedTypeSymbolExtensions` (`IsClosedRegularUnion`, `IsDeclaredClosed`, `IsNestedIn`, `IsFileLocalOrNestedInFileLocalType`), `RegularUnionSourceGenerator.CreateSeedOrNull` and `CreateSourceGenContext`, `ThinktectureRuntimeExtensionsAnalyzer.CheckRegularUnionsInBaseChain`, `ThinktectureRuntimeExtensionsRegularUnionCoverageAnalyzer` |
| Rules of the C# 15 union attribute disagree -- a rule that TTRESG085 knows and `FindCSharpUnionObstacles` does not know makes the generator emit the attribute, and the analyzer then reports TTRESG085 at the generated attribute. The compiler drops an analyzer diagnostic at a location in a generated file, so the user sees no message | `AdHocUnionSourceGenerator.FindCSharpUnionObstacles`, `ThinktectureRuntimeExtensionsAnalyzer.CheckAdHocUnionCompilerUnionAttribute`, `CSharpUnionObstacleRows` (`RoslynTests.Shared`, the shared rows of the tests of both rules) |

### Key Directories

- **`src/Thinktecture.Runtime.Extensions`** -- Core library (interfaces, attributes, runtime helpers)
- **`src/Thinktecture.Runtime.Extensions.SourceGenerator`** -- Source Generators
- **`src/Thinktecture.Runtime.Extensions.Analyzers`** -- Roslyn diagnostic analyzers and code fix provider
- **`src/Thinktecture.Runtime.Extensions.Refactorings`** -- Roslyn code refactorings (IDE light-bulb actions)
- **`src/Thinktecture.Runtime.Extensions.Roslyn.Sources`** -- Shared Roslyn source files compiled into SourceGenerator, Analyzers, and Refactorings (via `<Compile Include>`, not a project reference)
- **Framework Integration** -- `.Json`, `.MessagePack`, `.Newtonsoft`, `.EntityFrameworkCore9/10/11`, `.AspNetCore`, `.Swashbuckle`
- **`src/Thinktecture.Runtime.Extensions.EntityFrameworkCore.Sources`** -- Shared sources of all `EntityFrameworkCore` packages (via `<Compile Include>`, not a project reference). A difference between EF Core versions is a feature constant that the csproj defines: `USE_FIND_COMPLEX_PROPERTY_FIX` (all supported versions), `USE_PROPERTY_ELEMENT_TYPE_CHANGED_CONVENTION` (all versions before EF Core 11) and `USE_ENTITY_FRAMEWORK_MEMBER_INFO_EXTENSIONS` (EF Core 11 and later). Before EF Core 11 the element type of a primitive collection is set after the property is added. Since EF Core 11 the property has the element type when it is added. In `ThinktectureConventionsPlugin.ProcessProperty` the conversion of the property type wins over the element type, because a type with an object factory can be a collection itself. A property that the user configured explicitly as a primitive collection stays a primitive collection. `PropertyInfoExtensions.IsCandidateProperty` calls the internal EF Core method `IsCandidateProperty(MemberInfo, bool needsWrite, bool publicOnly)` by reflection, so that the library adds exactly the properties that the loaded EF Core version discovers by convention. This is the only EF Core API that the sources call by reflection. EF Core 9 and 10 declare the method in `System.Reflection.PropertyInfoExtensions`, EF Core 11 declares it in `System.Reflection.EntityFrameworkMemberInfoExtensions`; both type names exist in all three versions, so only the lookup of the method shows which type declares it. The EF11 csproj defines `USE_ENTITY_FRAMEWORK_MEMBER_INFO_EXTENSIONS`, which selects `System.Reflection.EntityFrameworkMemberInfoExtensions`; without the constant the lookup uses `System.Reflection.PropertyInfoExtensions`. When the method is missing, the first call throws an `InvalidOperationException` that names the expected type and method and the version of the loaded EF Core assembly; do not replace the call by a local copy of the rule. The guard tests `UseThinktectureValueConverters_PropertyDiscovery` and `InternalEntityFrameworkCoreApiTests` run in every `EntityFrameworkCore*.Tests` project. Each `EntityFrameworkCore` csproj references `Microsoft.EntityFrameworkCore` and `Microsoft.EntityFrameworkCore.Relational` with a `VersionOverride` range `[<lower bound>, <next major>.0.0-a)`, so that the package accepts one EF Core major version only. `-a` also excludes the preview and release candidate versions of the next major version, and each of these projects suppresses the pack warning NU5104 for it. `Directory.Packages.props` has no entry for these two packages; its EF Core entries are the provider versions of the tests and samples.
- **`test/Thinktecture.Runtime.Extensions.Tests.Shared`** -- Shared test types (Smart Enums, Value Objects, Unions) and string utilities, referenced by all test projects. `Analyzers.Tests` and `Refactorings.Tests` reference its net9.0 build on every target framework, because they pass the assembly to in-memory compilations. On net11.0 the project compiles as C# 15 and .NET 11 has `IsClosedTypeAttribute` and `UnionAttribute`, therefore its regular unions without a modifier are `closed` there, and its ad hoc unions without an obstacle are C# unions. Its ad hoc unions with an obstacle carry `SkipCSharpUnion = true`. The project suppresses TTRESG111 with `#pragma warning disable` at its three unions that are declared `abstract`.
- **`test/Thinktecture.Runtime.Extensions.RoslynTests.Shared`** -- Shared Roslyn test infrastructure (nullable warning handling, `CSharp15Polyfills` source for tests that use `union` or `closed`, `TestReferenceAssemblies` with the framework references of all in-memory test compilations), referenced by SourceGenerator.Tests, Analyzers.Tests, and Refactorings.Tests
- **`test/Thinktecture.Runtime.Extensions.CSharp15.Tests`** -- Runtime tests that need C# 15 (`union`, `closed`). `LangVersion` 15, targets net9.0, net10.0 and net11.0, internal polyfills of the compiler support types on net9.0 and net10.0.
- **`agent-skills/`** -- Git submodule of https://github.com/PawelGerr/agent-skills. The AI agent skill of this library lives in `agent-skills/skills/thinktecture-runtime-extensions/` (`SKILL.md` plus `references/*.md`). Other folders under `agent-skills/skills/` belong to other libraries and must never be edited from this repository.
- **`skills/`** -- Holds only the redirect stub `skills/thinktecture-runtime-extensions/SKILL.md` for users who installed the skill from this repository. Do not edit it as the skill. The stub is removed after one or two releases.
- **`.claude/backlog/`** -- The backlog of open work that no current task covers: one Markdown file per topic, and a folder with the same name for the material of a topic. `.claude/backlog/` is never committed. It exists only in the main working tree, which is the parent directory of `git rev-parse --path-format=absolute --git-common-dir`, and not in a linked worktree. Before the first write in a clone, run `git check-ignore -q .claude/backlog/x`; when it fails, add the line `/.claude/backlog/` to the file that `git rev-parse --git-path info/exclude` names.

### Key Files

- `Thinktecture.Runtime.Extensions.slnx` -- Main solution file (.slnx format)
- `Directory.Build.props` -- Global MSBuild properties (version, framework targets)
  - **Version bump** (`VersionPrefix`): the source generator writes its assembly version into every generated file (`[global::System.CodeDom.Compiler.GeneratedCodeAttribute("Thinktecture.Runtime.Extensions.SourceGenerator", "X.Y.Z.0")]`). In the same commit, replace the old `"X.Y.Z.0"` with the new one in all `*.verified.txt` files under `test/` (about 2,000 files); otherwise all snapshot tests fail.
- `Directory.Packages.props` -- Centralized NuGet package version management (central versions here; a project that needs another version states it with `VersionOverride`, and the `EntityFrameworkCore` projects state their EF Core version ranges this way; `test/Directory.Packages.props` imports it and overrides only the Roslyn version of the test projects)
- `src/Thinktecture.Runtime.Extensions/Thinktecture.Runtime.Extensions.csproj` -- packs `Thinktecture.Runtime.Extensions.props` into `build/$(TargetFramework)/` and `buildTransitive/$(TargetFramework)/`. The target framework folder makes NuGet reject a project with an older target framework (NU1202). A file directly under `build/` would make the package compatible with every framework; such a project would restore and then fail with CS0246. `$(TargetFramework)` has a value only while the project has the singular `TargetFramework` property. With `TargetFrameworks` the path is wrong and pack fails with NU5129, which this project treats as an error. A second target framework needs one entry per framework.
- `global.json` -- .NET SDK version specification
- `.editorconfig` -- Code style configuration (especially `src/.editorconfig`)
- `.github/workflows/ci.ps1` -- Sets the version suffix of a CI build and of a prerelease tag. It appends `VersionSuffix` to the `PropertyGroup` of every csproj under `src`, therefore every csproj under `src` must have exactly one `PropertyGroup`. With a second `PropertyGroup` the script reports no error and writes the suffix only into the last `PropertyGroup`; when that group has a condition, the build can lose the suffix. For a tag, the script throws when the version of the tag differs from `VersionPrefix` in `Directory.Build.props`, because the tag sets only the suffix. `.github/workflows/ci.tests.ps1` tests the script, and the workflow runs it before it sets the version.
- `context7.json` -- Holds only `url` and `public_key`. The Context7 configuration (rules, excluded folders and files) is managed in the Context7 web interface and not in this file.

### Documentation (Dual-Audience)

The following documentation files in `docs/` are read by both humans and AI agents. When writing or updating these files, use clear, structured language that serves both audiences:

- `Smart-Enums.md`, `Smart-Enums-Customization.md`, `Smart-Enums-Performance.md`, `Smart-Enums-Framework-Integration.md` -- Smart Enum documentation
- `Value-Objects.md`, `Value-Objects-Customization.md`, `Value-Objects-Framework-Integration.md` -- Value Object documentation
- `Discriminated-Unions.md`, `Discriminated-Unions-Customization.md`, `Discriminated-Unions-Framework-Integration.md` -- Discriminated Union documentation
- `Analyzer-Diagnostics.md` -- Analyzer diagnostic rules reference
- `Object-Factories.md` -- Object factory documentation
- `Serilog.md` -- Serilog destructuring policy for structured logging
- `Source-Generator-Configuration.md` -- Source generator configuration options
- `AI-Coding-Assistants.md` -- The agent skill (`npx skills` CLI and Claude Code plugin from the `agent-skills` submodule) and Context7 (MCP) support for AI coding assistants
- `Migrations.md`, `Migration-from-v6-to-v7.md`, `Migration-from-v7-to-v8.md`, `Migration-from-v8-to-v9.md`, `Migration-from-v9-to-v10.md`, `Migration-from-v10-to-v11.md` -- Migration guides
- `Home.md`, `_Sidebar.md` -- Wiki navigation
- `Empty-....md`, `SingleItem.md`, `ToReadOnlyCollection.md`, `TrimOrNullify.md` -- Utility/helper documentation
- `articles/` -- In-depth articles on Smart Enums, Value Objects, and Discriminated Unions

**Documentation conventions:**

- Use `Console.WriteLine` in doc examples, not logger injection -- unless the example specifically demonstrates closure/capture patterns
- Keep example items consistent across documentation pages -- reuse the same enum items (e.g., Electronics, Clothing, Food) rather than switching between different items within or across pages

**The AI skill mirrors the docs.** Whenever you change anything under `docs/`, you MUST apply the corresponding update to `agent-skills/skills/thinktecture-runtime-extensions/` (the matching `references/*.md` page, and `SKILL.md` if the package list or routing table is affected). Docs and skill must never drift. The skill lives in the git submodule `agent-skills/`: change the files in the submodule, commit in `agent-skills`, then commit the updated submodule pointer in this repository. Push `agent-skills` before this repository; the local git config `push.recurseSubmodules on-demand` does this automatically. Never edit folders of other libraries under `agent-skills/skills/`.

**Legacy documentation is frozen.** The `docs/version-7/`, `docs/version-8/`, `docs/version-10/` directories and `docs/Version-7.x.x.md`, `docs/Version-8.x.x.md`, `docs/Version-10.x.x.md` files are archived and must NEVER be read, updated, or modified. Ignore them completely -- they do not exist for the purposes of any task.

---

## Tier 1: Cross-Cutting Policies

These rules apply to ALL tasks. They are mandatory and non-negotiable.

### Workflow

**Alignment Before Action**

Before making any changes, confirm you understand the user's intent. If a request is ambiguous, ask a clarifying question rather than guessing. Restate the goal in your own words when the task is non-trivial. A wrong assumption caught early costs nothing; one caught after 50 tool calls wastes the entire context window.

**Context Management**

- Before starting follow-up tasks in the same conversation, assess whether accumulated context is becoming large. If so, recommend the user start a fresh conversation to avoid degraded performance.
- When resuming work from a previous session, re-read the relevant source files rather than relying on stale context -- code may have changed.

**Self-Review Before Completion**

Before declaring any implementation task done, verify:

- Re-read the final state of all changed files (not from memory — actually re-read them)
- The code compiles: `dotnet build --no-incremental` (or targeted project build)
- Affected tests pass: `dotnet test --filter "FullyQualifiedName~RelevantTest"`
- For source generator changes: state object `Equals`/`GetHashCode` includes all new fields
- No unintended files were modified (check `git diff --stat`)
- Generated code follows the Code Style Policy (fully qualified names, no conditional compilation, no `using` directives)
- Check for inconsistent naming and unhandled edge cases that the compiler won't catch
- Final gut-check: "Would a staff engineer approve this?" — if anything feels over-engineered,
  unnecessarily clever, or under-justified, simplify before presenting.

Do not skip self-review to save time. Catching an issue before the user sees it is always faster than a correction round-trip.

**Planning**

- If you hit a wall during implementation (e.g., an approach turns out to be infeasible, or you discover an unexpected dependency), stop and re-plan rather than forcing the original approach. Communicate the obstacle and revised plan to the user.
- This reinforces the existing delegation rule: tasks touching 3+ concerns (design, implementation, testing, review, documentation) require subagent delegation, not inline plans.

**After Corrections**

When the user corrects you:

1. Acknowledge the correction explicitly.
2. Identify the root cause of the mistake (wrong assumption, missed policy, outdated knowledge).
3. Check whether the same mistake could apply elsewhere in your current work.
4. If the correction reveals a gap in CLAUDE.md or the task guides, suggest an update.
5. If the correction reveals a recurring pattern or project-specific knowledge not covered by CLAUDE.md, persist it as a Serena memory under `lessons/[topic]` (e.g., `lessons/source-generators`, `lessons/testing`). Keep entries concise: one paragraph per lesson, prefixed with the date.

At session start, check `list_memories` for `lessons/` entries relevant to your current task. These are supplementary -- CLAUDE.md and guide files remain the authoritative source.

Do not repeat the same mistake twice. If a correction contradicts your training data, the correction wins -- this project's CLAUDE.md and guide files are the authoritative source.

### Zero-Hallucination Policy

**NEVER write, plan, or design code that calls an external API without first verifying its signature via Context7.** This includes .NET BCL methods you think you know. Training data may be outdated or wrong -- always verify.

**Early trigger**: If the user's prompt names a specific external API by name (e.g., `JsonSerializer.Deserialize`, `ISpanParsable<T>.Parse`), verify that API as your first action -- before any codebase exploration. See Pre-Flight Protocol Step 1.

**What Requires Verification**: All external APIs -- .NET BCL (`System.*`, `Microsoft.*`), Roslyn APIs (`Microsoft.CodeAnalysis.*`), serialization frameworks (System.Text.Json, MessagePack, Newtonsoft.Json), testing frameworks (xunit.v3, AwesomeAssertions, Verify.XunitV3), framework integrations (EF Core, ASP.NET Core, Swashbuckle), and any third-party NuGet package.

**Verification Workflow** (mandatory, not optional):

1. **Recognize**: The task involves an external API (named in the prompt or needed for implementation).
2. **Stop**: Do not write the code yet. Do not defer verification until later.
3. **Verify via Context7 MCP**: Call `mcp__context7__resolve-library-id` then `mcp__context7__query-docs` to confirm the exact method signature, parameters, and return type.
4. **Implement**: Base all implementation decisions on verified documentation only.

Skipping step 3 is a policy violation, even if you are confident you know the API. "I'll verify later" is also a violation -- verify now.

> **Common violation**: User says "Add a method using JsonSerializer.Deserialize with JsonTypeInfo." Agent explores the codebase for 20+ tool calls, then writes code using the API from memory. **This is wrong.** The agent's first tool call should have been `resolve-library-id` for System.Text.Json.

**Internal Code is Authoritative**: For this repository, use Serena tools (`find_symbol`, `get_symbols_overview`, `search_for_pattern`) to read actual source code. Do not use Context7 for internal APIs.

**When Context7 Lacks the Information**: Use web search as fallback. If that also fails, tell the user: "I could not verify [API]. I need clarification before proceeding." Never guess.

### Code Style Policy

**General**:

- Follow `.editorconfig` settings (especially `src/.editorconfig`)
- XML documentation required for all publicly visible types and members in `src/Thinktecture.Runtime.Extensions` and framework integration projects
- XML documentation NOT required in source generator, analyzer, test, and sample projects
- Do not use `#region`/`#endregion`
- Every branch of an `if`/`else` chain has braces; `else if` continues the chain and needs no extra braces. The rule covers all hand-written C# code (product, tests and samples). An `if` without `else` may stay without braces.
- Do not use `[InternalsVisibleTo]` -- this project does not expose internals across assemblies. If test or integration code needs access, expose it through public or internal (pubternal) API design instead
- In XML documentation, wrap code tokens like `true`, `false`, `null`, `default(T)` in `<c>` tags
- A null check on an expression whose static type is a reference type uses `ReferenceEquals(x, null)` and not a pattern (`x is null`, `x is not null`, a `null` arm of a switch): in C# 15 a pattern on an expression whose static type is a union type tests the content, not the reference. Write `object.ReferenceEquals` where the unqualified name does not bind to `System.Object.ReferenceEquals`. Generated code tests every `Nullable<T>` operand with `HasValue` (`!x.HasValue`, `x.HasValue`). Hand-written code uses `HasValue` when `T` is a struct union type, for example `Nullable<TUnion>`, because a pattern on such a `Nullable<T>` tests the content. Hand-written code may keep the pattern on any other `Nullable<T>`. A type parameter without a reference type constraint keeps the pattern, because `ReferenceEquals` would box it. A `null` subpattern of a property pattern (`{ P: null }`, `{ P: not null }`) stays, unless the static type of the property is a union type. A cast to `object` in front of a pattern, `(object?)x is null`, is not used; write `ReferenceEquals(x, null)`. `x is { }`, `?.`, `??` and `== null` are not affected. A test that asserts the pattern semantics of a C# 15 union type keeps its pattern and marks the line with a comment that starts with `// Pattern on the union type:`.

**Source Generator Code** (treat as a checklist -- verify all items before presenting code):

- All generators implement `IIncrementalGenerator` with the incremental pipeline pattern
- State objects must implement `IEquatable<T>` with proper `Equals` and `GetHashCode` -- this is critical for incremental generation caching
- State objects must be lightweight: extract data from `ISymbol` into plain properties, never carry `ISymbol` references
- Use `ImmutableArray<T>` for collections in state objects
- Use `unchecked` blocks in `GetHashCode` implementations with the `(hashCode * 397) ^ ...` pattern
- Code generators use `StringBuilder` for output construction
- Use Fully Qualified Names: Use `global::` prefix for type references (e.g., `global::System.ArgumentException`) -- do not generate using directives. Exception: C# language keywords (`string`, `int`, `bool`, etc.) are used as-is
- Generated code assumes net9.0, the minimum target framework of the runtime library, and contains no conditional compilation. It compiles as C# 13, the default language version of net9.0. Syntax of a newer language version is emitted only when the generator finds that the compilation supports it. A feature that needs a newer framework needs a design decision first (guard in the emitted code plus a matching target of the runtime library). `closed` on regular unions is decided at generation time by `SupportsClosedTypes`, and the union attribute on ad hoc unions by `SupportsUnionTypes`; the emitted code has no guard.
- Generated files use file-scoped namespaces
- Use constants from `Thinktecture.CodeAnalysis.Constants` for well-known names (method names, type names, etc.) -- do not use hardcoded strings or local constants for values already defined there

**Runtime Library Code**:

- Public API surface must have XML documentation
- Internal implementation classes go in `Thinktecture.Internal` namespace
- Use `[MethodImpl(MethodImplOptions.AggressiveInlining)]` for performance-critical small methods
- Thread `CancellationToken` through long-running operations

**Analyzer Code**:

- Diagnostic IDs use `TTRESG` prefix (e.g., `TTRESG001`)
- Category is `Constants.ANALYZER_CATEGORY` (`"ThinktectureRuntimeExtensionsAnalyzer"`); the internal usage analyzer uses `Constants.INTERNAL_USAGE_ANALYZER_CATEGORY`
- Enable concurrent execution: `context.EnableConcurrentExecution()`
- Configure generated code analysis: `context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None)`. The one exception is `ThinktectureRuntimeExtensionsRegularUnionCoverageAnalyzer`: it uses `GeneratedCodeAnalysisFlags.Analyze` without `ReportDiagnostics`, because a class that only another source generator declares is not analyzed with `None`, and the compiler drops an analyzer diagnostic at a location in generated code. It therefore reports at the class when `SymbolAnalysisContext.IsGeneratedCode` is `false`, and at the union declaration otherwise.
- Report diagnostics with precise locations

**Test Code**:

- Use xunit.v3 as the test framework (xUnit v3 -- different API surface from v2)
- Use AwesomeAssertions for fluent assertions
- Use Verify.XunitV3 for snapshot testing generated code
- Test naming: `Should_[ExpectedBehavior]_when_[Condition]`
- An in-memory test compilation takes its framework references from `TestReferenceAssemblies` (`RoslynTests.Shared`) and not from the test host (`AppDomain.CurrentDomain.GetAssemblies()`, `typeof(object).Assembly.Location`, `TRUSTED_PLATFORM_ASSEMBLIES`), so that a test has the same result on every target framework. A test passes every other assembly that its source needs explicitly. The only exception is the test `Guid_and_Uri_of_implementation_assemblies_should_use_cached_state` in `TypedMemberStateFactoryTests`, which covers the implementation assemblies `System.Private.CoreLib.dll` and `System.Private.Uri.dll`. The tests of `TypedMemberStateFactoryProvider` also use `TestReferenceAssemblies.FrameworkNet100` and `TestReferenceAssemblies.FrameworkNet110`, because the provider stores the factory of .NET 9, of .NET 10 and of .NET 11 each in its own field, and the factories of the other versions in a dictionary. The tests of `TypedMemberStateFactoryProvider` also use compilations without references. The test of the dictionary declares `System.Object` itself in such a compilation (`CreateCompilationWithOwnCoreLibrary`) and uses major versions that no reference set has.

**Target Frameworks**:

- Runtime packages target net9.0, including `EntityFrameworkCore9`; `EntityFrameworkCore10` targets net10.0 and `EntityFrameworkCore11` targets net11.0; the source generator, the analyzers and the refactorings target netstandard2.0
- Test projects run on net9.0, net10.0 and net11.0; `EntityFrameworkCore9.Tests` runs on net9.0 only; `EntityFrameworkCore10.Tests` runs on net10.0 only; `EntityFrameworkCore11.Tests` runs on net11.0 only
- Run the affected test projects on each of their target frameworks

**Generated Code Patterns** (rules for what source generators emit):

- Generated arithmetic operators: implement both checked and unchecked versions
- Thread `IFormatProvider` through all generated parsing/formatting methods
- Use `StaticAbstractInvoker.ParseValue<TKey>` for zero-allocation span-based parsing
- A null check in generated code follows the same rule with `global::System.Object.ReferenceEquals(x, null)`. A template whose operand type is known only at generation time uses `AppendNullCheckPrefix` / `AppendNullCheckSuffix` with `IsReferenceType` and `IsNullableStruct` of the operand's state. The helpers write `global::System.Object.ReferenceEquals(x, null)` for a reference type, `!x.HasValue` or `x.HasValue` for a `Nullable<T>`, and `x is null` or `x is not null` for any other operand.
- Exception to the null check rule for a type parameter: the `HasValue` of an ad-hoc union with `[System.Runtime.CompilerServices.Union]` (`AdHocUnionCodeGenerator.GenerateHasValue`) tests a type parameter member with `global::System.Object.ReferenceEquals` and not with a pattern: in the arm of a stateful member and in the `default(T)` arm of a stateless member. The arm of a stateful member has one text for a reference type member and for a type parameter member, and the boxed value is `null` only when the value is `null`, so the result equals the pattern. A value type argument of the type parameter is boxed in these arms. Do not replace these two texts by `AppendNullCheckPrefix` / `AppendNullCheckSuffix`.
- Generated ad-hoc union code has no nullable warning. A value that can be `null` gets an annotated type and no suppression: a stateless type parameter member is `T?` (see "Setting Interdependencies"), and the cached boxed default of a stateless `Nullable<T>` member is declared nullable. For the remaining cases the generator adds the null suppression `!` only where it knows that the value is not `null` or that the value is never read: the arm of a stateful member in `Value` that reads the untyped shared field, the assignment of the null-annotated parameter of the indexed constructor to a typed single backing field of a reference type, and the initializer `= null!` of such a field when a stateless member assigns nothing to it (`HasNonNullableTypedSharedField`). `AppendTypeFullyQualifiedWithoutNullAnnotation` removes the `?` of an annotated type parameter as well, so that `typeof` has one text for every annotated member (`typeof(T)`); `typeof(T?)` would be legal as well.

These policies are the single source of truth. There are no separate policy files.

---

## Tier 2: Task Guides

When starting a task, identify the user's intent and load **one** guide for detailed workflow instructions. See Pre-Flight Protocol Step 2.

**Your next tool call after reading this file must be loading the matched guide.** Do not call `find_symbol`, `search_for_pattern`, `get_symbols_overview`, or any codebase exploration tool before loading the guide. The guide contains project-specific patterns and constraints that override general knowledge.

> **Common violation**: User says "I want to add feature X." Agent immediately calls find_symbol or search_for_pattern to explore the codebase. **This is wrong.** The agent should load `guides/DESIGN-DISCUSSION.md` first, then follow the workflow inside it.

| User Intent                              | Load Guide                             | Agent (if complex)                                     |
|------------------------------------------|----------------------------------------|--------------------------------------------------------|
| Bug report / "X doesn't work"            | `guides/INVESTIGATION.md`              | `bug-investigator`                                     |
| Feature request / "I want to add X"      | `guides/DESIGN-DISCUSSION.md`          | `design-advisor` then `feature-implementation-planner` |
| "Implement the plan"                     | `guides/IMPLEMENTATION.md`             | `feature-implementer`                                  |
| Write/update tests                       | `guides/TESTING.md`                    | `test-writer`                                          |
| Troubleshooting / quick fix              | `guides/INVESTIGATION.md`              | (inline response)                                      |
| Review code changes                      | `guides/INVESTIGATION.md`              | `feature-reviewer`                                     |
| Write user documentation                 | (no guide needed -- embedded in agent) | `documentation-updater`                                |
| "How do I add a new analyzer/attribute?" | `guides/IMPLEMENTATION.md`             | (inline response)                                      |

**Before ANY code changes, follow the Cross-Cutting Policies above** (they are already in this file).

**Serena memories** -- read when working in related areas (check `list_memories` for available topics).

### Task Delegation to Subagents

**Delegation means spawning a subagent via the Task tool.** Creating an inline plan is NOT delegation. If you find yourself writing an implementation plan longer than 10 lines, stop and delegate instead.

**ALWAYS delegate when the user's request involves 3 or more of:** design, implementation, testing, review, documentation. This is a hard trigger -- do not override it. See Pre-Flight Protocol Step 3.

**Also delegate when:**

- Implementing a new feature (multi-step)
- Writing comprehensive tests
- Updating documentation after changes
- Reviewing completed implementations

**Do NOT delegate:**

- Single-file edits, quick bug fixes, simple refactoring, answering questions
- Note: if the user's request explicitly includes "tests and documentation" alongside implementation, that is 3+ phases and ALWAYS triggers delegation, even if it looks like a simple feature

**Typical workflow for a feature request:**

1. `design-advisor` -- discuss design and tradeoffs
2. `feature-implementation-planner` -- create detailed implementation plan
3. `feature-implementer` -- write code
4. `test-writer` -- add tests
5. `feature-reviewer` -- review changes
6. `documentation-updater` -- update docs

> **Common violation**: User asks for "feature X including tests and documentation." Agent produces a 200-line inline implementation plan. **This is wrong.** The agent should say "This requires multiple specialized phases. I'll coordinate subagents." and spawn the first agent.

---

## Tier 3: Detailed Reference

Load these only when you need exact specifications during a task. Do not load preemptively.

| Resource                  | When to Load                                                                   |
|---------------------------|--------------------------------------------------------------------------------|
| `reference/ATTRIBUTES.md` | Need exact attribute property names, types, defaults, or configuration options |
