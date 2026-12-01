using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Thinktecture.CodeAnalysis.AdHocUnions;

[Generator]
public sealed class AdHocUnionSourceGenerator() : ThinktectureSourceGeneratorBase(20_000), IIncrementalGenerator
{
   public void Initialize(IncrementalGeneratorInitializationContext context)
   {
      var options = GetGeneratorOptions(context);

      SetupLogger(context, options);

      InitializeUnionSourceGen(context, options);
   }

   private void InitializeUnionSourceGen(
      IncrementalGeneratorInitializationContext context,
      IncrementalValueProvider<GeneratorOptions> options)
   {
      InitializeGenericUnionSourceGen(context, options, Constants.Attributes.Union.FULL_NAME_AD_HOC_2_TYPES);
      InitializeGenericUnionSourceGen(context, options, Constants.Attributes.Union.FULL_NAME_AD_HOC_3_TYPES);
      InitializeGenericUnionSourceGen(context, options, Constants.Attributes.Union.FULL_NAME_AD_HOC_4_TYPES);
      InitializeGenericUnionSourceGen(context, options, Constants.Attributes.Union.FULL_NAME_AD_HOC_5_TYPES);
      InitializeGenericUnionSourceGen(context, options, Constants.Attributes.Union.FULL_NAME_2_TYPES);
      InitializeGenericUnionSourceGen(context, options, Constants.Attributes.Union.FULL_NAME_3_TYPES);
      InitializeGenericUnionSourceGen(context, options, Constants.Attributes.Union.FULL_NAME_4_TYPES);
      InitializeGenericUnionSourceGen(context, options, Constants.Attributes.Union.FULL_NAME_5_TYPES);
      InitializeNonGenericUnionSourceGen(context, options, Constants.Attributes.Union.FULL_NAME_AD_HOC);
   }

   private void InitializeGenericUnionSourceGen(
      IncrementalGeneratorInitializationContext context,
      IncrementalValueProvider<GeneratorOptions> options,
      string fullyQualifiedMetadataName)
   {
      InitializeUnionSourceGen(context, options, fullyQualifiedMetadataName, GetSourceGenContextOrNullForGeneric);
   }

   private void InitializeNonGenericUnionSourceGen(
      IncrementalGeneratorInitializationContext context,
      IncrementalValueProvider<GeneratorOptions> options,
      string fullyQualifiedMetadataName)
   {
      InitializeUnionSourceGen(context, options, fullyQualifiedMetadataName, GetSourceGenContextOrNullForNonGeneric);
   }

   private void InitializeUnionSourceGen(
      IncrementalGeneratorInitializationContext context,
      IncrementalValueProvider<GeneratorOptions> options,
      string fullyQualifiedMetadataName,
      Func<GeneratorAttributeSyntaxContext, CancellationToken, SourceGenContext?> getSourceGenContextOrNull)
   {
      var unionTypeOrError = context.SyntaxProvider
                                    .ForAttributeWithMetadataName(fullyQualifiedMetadataName,
                                                                  IsCandidate,
                                                                  getSourceGenContextOrNull)
                                    .SelectMany(static (state, _) => state.HasValue
                                                                        ? [state.Value]
                                                                        : ImmutableArray<SourceGenContext>.Empty);

      var validStates = unionTypeOrError.SelectMany(static (state, _) => !ReferenceEquals(state.ValidState, null)
                                                                            ? [state.ValidState]
                                                                            : ImmutableArray<AdHocUnionSourceGenState>.Empty);

      InitializeUnionTypeGeneration(context, validStates, options);

      InitializeDiagnosticReporting(context, unionTypeOrError);
      InitializeExceptionReporting(context, unionTypeOrError);
   }

   private static bool IsCandidate(SyntaxNode syntaxNode, CancellationToken cancellationToken)
   {
      return syntaxNode is ClassDeclarationSyntax or StructDeclarationSyntax;
   }

   private SourceGenContext? GetSourceGenContextOrNullForGeneric(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
   {
      return GetSourceGenContextOrNull(
         context,
         static (attributeClass, _) => attributeClass.TypeArguments.IsDefaultOrEmpty ? [] : attributeClass.TypeArguments,
         cancellationToken);
   }

   private SourceGenContext? GetSourceGenContextOrNullForNonGeneric(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
   {
      return GetSourceGenContextOrNull(
         context,
         static (_, constructorArguments) =>
         {
            if (constructorArguments.IsDefaultOrEmpty)
               return [];

            ImmutableArray<ITypeSymbol>.Builder? types = null;
            var foundNull = false;

            for (var i = 0; i < constructorArguments.Length; i++)
            {
               var argument = constructorArguments[i];

               if (argument.IsNull)
               {
                  foundNull = true;
                  continue;
               }

               if (foundNull || argument.Value is not ITypeSymbol type)
                  return [];

               (types ??= ImmutableArray.CreateBuilder<ITypeSymbol>(constructorArguments.Length)).Add(type);
            }

            return types?.Count > 0 ? types.DrainToImmutable() : [];
         },
         cancellationToken);
   }

   private static SourceGenContext? GetSourceGenContextOrNull(
      GeneratorAttributeSyntaxContext context,
      Func<INamedTypeSymbol, ImmutableArray<TypedConstant>, ImmutableArray<ITypeSymbol>> getMemberTypes,
      CancellationToken cancellationToken)
   {
      var tds = (TypeDeclarationSyntax)context.TargetNode;

      try
      {
         var type = (INamedTypeSymbol)context.TargetSymbol;

         if (type.TypeKind == TypeKind.Error)
            return null;

         if (context.Attributes.IsDefaultOrEmpty)
            return null;

         if (context.Attributes.Length > 1)
            return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.TypeMustNotHaveMoveThanOneDiscriminatedUnionAttribute, [type.ToMinimallyQualifiedDisplayString()]);

         var attributeData = context.Attributes[0];

         if (ReferenceEquals(attributeData.AttributeClass, null))
            return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringCodeAnalysis, [type.ToMinimallyQualifiedDisplayString(), "Could not resolve discriminated union attribute type"]);

         if (attributeData.AttributeClass.TypeKind == TypeKind.Error)
            return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringCodeAnalysis, [type.ToMinimallyQualifiedDisplayString(), "Discriminated union attribute has TypeKind=Error"]);

         var memberTypeSymbols = getMemberTypes(attributeData.AttributeClass, attributeData.ConstructorArguments);

         SourceGenDiagnostic? warning = null;
         ITypeParameterSymbol? firstAllowsRefLikeTypeParam = null;
         var hasMemberTypeWithTypeParameter = false;

         if (type.Arity == 0)
         {
            for (var i = 0; i < memberTypeSymbols.Length; i++)
            {
               var maxIndex = memberTypeSymbols[i].GetMaxTypeParamRefIndex();

               if (maxIndex > 0)
                  return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.TypeParamRefOnNonGenericUnion, [maxIndex, type.ToMinimallyQualifiedDisplayString()]);
            }
         }
         else
         {
            var anyTypeParamRefResolved = false;
            var resolvedBuilder = ImmutableArray.CreateBuilder<ITypeSymbol>(memberTypeSymbols.Length);

            for (var i = 0; i < memberTypeSymbols.Length; i++)
            {
               var (resolved, maxIndex) = memberTypeSymbols[i].ResolveTypeParamRefs(type.TypeParameters, context.SemanticModel.Compilation);

               if (maxIndex > type.Arity)
                  return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.TypeParamRefIndexOutOfRange, [maxIndex, type.ToMinimallyQualifiedDisplayString(), type.Arity]);

               if (maxIndex > 0)
                  anyTypeParamRefResolved = true;

               resolvedBuilder.Add(resolved);
            }

            hasMemberTypeWithTypeParameter = anyTypeParamRefResolved;

            if (!anyTypeParamRefResolved)
               warning = new SourceGenDiagnostic(tds, DiagnosticsDescriptors.GenericUnionWithoutTypeParamRef, [type.ToMinimallyQualifiedDisplayString()]);

            memberTypeSymbols = resolvedBuilder.DrainToImmutable();

            for (var i = 0; i < type.TypeParameters.Length; i++)
            {
               if (!type.TypeParameters[i].AllowsRefLikeType)
                  continue;

               firstAllowsRefLikeTypeParam = type.TypeParameters[i];
               break;
            }

            if (!ReferenceEquals(firstAllowsRefLikeTypeParam, null))
               return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.AllowsRefStructNotSupportedOnAdHocUnion, [type.ToMinimallyQualifiedDisplayString(), firstAllowsRefLikeTypeParam.Name]);
         }

         if (memberTypeSymbols.Length < 2)
            return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.AdHocUnionMustHaveAtLeastTwoMemberTypes, [type.ToMinimallyQualifiedDisplayString()]);

         var diagnostic = AttributeInfo.TryCreate(type, out var attributeInfo);

         if (diagnostic is not null)
            return new SourceGenDiagnostic(tds, diagnostic.Value.Descriptor, diagnostic.Value.Args);

         var factory = TypedMemberStateFactoryProvider.GetFactoryOrNull(context.SemanticModel.Compilation);

         if (ReferenceEquals(factory, null))
            return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringCodeAnalysis, [type.ToMinimallyQualifiedDisplayString(), "Could not fetch type information for code generation of a discriminated union"]);

         // Resolve and normalize SingleBackingFieldType at the symbol layer; pass only plain data
         // into AdHocUnionSettings so the settings/state objects stay free of ISymbol/Compilation
         // references (required for source-generator incremental caching).
         var rawSingleBackingFieldType = context.Attributes[0].FindSingleBackingFieldType();
         var hasSingleBackingFieldType = !ReferenceEquals(rawSingleBackingFieldType, null);
         var singleBackingFieldTypeInfo = NormalizeSingleBackingFieldType(context, rawSingleBackingFieldType, type, out var resolvedSingleBackingFieldType);

         var settings = new AdHocUnionSettings(context.Attributes[0],
                                               memberTypeSymbols.Length,
                                               hasSingleBackingFieldType,
                                               singleBackingFieldTypeInfo);

         // A type with 'System.Runtime.CompilerServices.UnionAttribute' is a C# 15 union. The user can write the attribute.
         // For a written attribute, 'FindCSharpUnionSemanticDifferences' lists every configuration that the C# compiler treats differently
         // from the generated members, and the differences make the generator report TTRESG112. The code is generated in every case.
         // Otherwise the generator adds it to the generated part when the setting 'SkipCSharpUnion' is not 'true', the compilation
         // supports C# 15 union types ('SupportsUnionTypes'), and the configuration of the union fits a C# union.
         // 'FindCSharpUnionObstacles' lists every configuration that does not fit, and each obstacle makes the generator
         // report TTRESG086 instead of adding the attribute. The code is still generated in that case, without the attribute.
         // For a C# 15 union the generator adds the non-boxing access pattern ('HasValue' and 'TryGetValue'),
         // so that a pattern on the union does not read the value property.
         // A member with one of these names that the user declares or inherits takes precedence, because a second declaration
         // does not compile (CS0102, CS0111) or hides the inherited member (CS0108). The same applies to a value property with such a name.
         // A union type with one of these names gets no member with that name, because a member cannot have the name of its enclosing type (CS0542).
         // A union in which a member type is or contains a type parameter gets no 'TryGetValue': a type parameter can be every type at run time,
         // and the conversion rules of C# do not describe that (there is no conversion from an unconstrained 'T' to 'string').
         var hasUserWrittenUnionAttribute = HasCompilerUnionAttribute(type);
         var isAutomaticCandidate = !hasUserWrittenUnionAttribute
                                    && context.Attributes[0].FindSkipCSharpUnion() != true
                                    && context.SemanticModel.Compilation.SupportsUnionTypes();
         List<string>? obstacles = isAutomaticCandidate ? FindCSharpUnionObstacles(type, settings, memberTypeSymbols, resolvedSingleBackingFieldType) : null;
         var emitCompilerUnionAttribute = isAutomaticCandidate && obstacles!.Count == 0;
         var isCompilerUnion = hasUserWrittenUnionAttribute || emitCompilerUnionAttribute;
         List<string>? semanticDifferences = hasUserWrittenUnionAttribute ? FindCSharpUnionSemanticDifferences(type, settings, memberTypeSymbols) : null;
         SourceGenDiagnostic? csharpUnionDiagnostic = null;

         if (obstacles is { Count: > 0 })
         {
            csharpUnionDiagnostic = new SourceGenDiagnostic(tds, DiagnosticsDescriptors.AdHocUnionNotCompatibleWithCSharpUnion, [type.ToMinimallyQualifiedDisplayString(), String.Join("; ", obstacles)]);
         }
         else if (semanticDifferences is { Count: > 0 })
         {
            csharpUnionDiagnostic = new SourceGenDiagnostic(tds, DiagnosticsDescriptors.AdHocUnionBehavesDifferentlyAsCSharpUnion, [type.ToMinimallyQualifiedDisplayString(), String.Join("; ", semanticDifferences)]);
         }

         var generateHasValue = isCompilerUnion
                                && type.Name != Constants.Members.HAS_VALUE
                                && settings.ValueMemberName != Constants.Members.HAS_VALUE
                                && !DeclaresOrInheritsMember(type, Constants.Members.HAS_VALUE);
         var canGenerateTryGetValue = isCompilerUnion
                                      && !hasMemberTypeWithTypeParameter
                                      && context.SemanticModel.Compilation is CSharpCompilation
                                      && type.Name != Constants.Methods.TRY_GET_VALUE
                                      && settings.ValueMemberName != Constants.Methods.TRY_GET_VALUE
                                      && !DeclaresOrInheritsMember(type, Constants.Methods.TRY_GET_VALUE);

         var memberTypeStates = ImmutableArray.CreateBuilder<AdHocUnionMemberTypeState>(memberTypeSymbols.Length);

         for (var i = 0; i < memberTypeSymbols.Length; i++)
         {
            var memberType = memberTypeSymbols[i];

            if (memberType.TypeKind == TypeKind.Error)
               return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringCodeAnalysis, [type.ToMinimallyQualifiedDisplayString(), $"The member type '{memberType.Name}' could not be resolved"]);

            var memberTypeSettings = settings.MemberTypeSettings[i];
            memberType = (memberType.IsReferenceType && (memberTypeSettings.IsNullableReferenceType || memberTypeSettings.IsStateless)) || (memberTypeSettings.IsStateless && memberType is ITypeParameterSymbol { IsValueType: false, IsReferenceType: false })
                            ? memberType.WithNullableAnnotation(NullableAnnotation.Annotated)
                            : memberType;
            var typeState = factory.Create(memberType);

            var typeDuplicateCounter = 0;

            for (var j = 0; j < memberTypeSymbols.Length; j++)
            {
               if (j == i)
               {
                  if (typeDuplicateCounter != 0)
                     ++typeDuplicateCounter;

                  continue;
               }

               if (!SymbolEqualityComparer.Default.Equals(memberType, memberTypeSymbols[j]))
                  continue;

               if (j > i && typeDuplicateCounter != 0)
                  break;

               ++typeDuplicateCounter;
            }

            if (!memberType.TryBuildMemberName(out var defaultName))
               return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringGeneration, [type.ToMinimallyQualifiedDisplayString(), $"Could not build name for type '{memberType.Name}'. The type must be a named type, an array or a parameter but found '{memberType.GetType().FullName}'."]);

            var name = memberTypeSettings.Name ??
                       (typeDuplicateCounter == 0 ? defaultName : defaultName + typeDuplicateCounter);

            if (String.IsNullOrWhiteSpace(name))
               return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringGeneration, [type.ToMinimallyQualifiedDisplayString(), $"The name for type '{memberType.Name}' must not be null nor empty."]);

            // The value of a stateless member is 'default(T)'. For a reference type and for 'Nullable<T>' that value is 'null',
            // and 'TryGetValue' never returns 'null'.
            var generateTryGetValue = canGenerateTryGetValue
                                      && !(memberTypeSettings.IsStateless && (memberType.IsReferenceType || typeState.IsNullableStruct))
                                      && !CanBeValueOfOtherMember((CSharpCompilation)context.SemanticModel.Compilation, memberTypeSymbols, i);

            memberTypeStates.Add(new AdHocUnionMemberTypeState(name,
                                                               defaultName,
                                                               typeDuplicateCounter,
                                                               typeState,
                                                               memberTypeSettings,
                                                               generateTryGetValue));
         }

         var state = new AdHocUnionSourceGenState(type,
                                                  type.GetContainingTypes(cancellationToken),
                                                  memberTypeStates.DrainToImmutable(),
                                                  settings,
                                                  attributeInfo,
                                                  generateHasValue,
                                                  emitCompilerUnionAttribute);

         if (warning.HasValue || csharpUnionDiagnostic.HasValue)
            return new SourceGenContext(state, null, warning, csharpUnionDiagnostic);

         return state;
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
         throw;
      }
      catch (Exception ex)
      {
         return new SourceGenException("Error during extraction of relevant information out of semantic model for generation of a discriminated union", ex, tds);
      }
   }

   private static bool HasCompilerUnionAttribute(INamedTypeSymbol type)
   {
      var attributes = type.GetAttributes();

      for (var i = 0; i < attributes.Length; i++)
      {
         if (attributes[i].AttributeClass.IsCompilerUnionAttribute())
            return true;
      }

      return false;
   }

   /// <summary>
   /// Lists every configuration of the ad hoc union that the C# compiler treats differently from the generated members.
   /// For a type with a written attribute 'System.Runtime.CompilerServices.UnionAttribute' the generator reports the list as TTRESG112.
   /// The differences are independent of each other, and the order of the list is fixed.
   /// The comments name the differences ('ConversionFromValue', 'PublicConstructor', 'HasValue', 'TryGetValue', 'UnionMemberProvider', 'StatelessNullable', 'StatelessTypeParameter'); the generator tests use these names.
   /// The compilation of a generator contains no generated code, therefore every constructor and member that is found here is written by the user.
   /// </summary>
   private static List<string> FindCSharpUnionSemanticDifferences(
      INamedTypeSymbol type,
      AdHocUnionSettings settings,
      ImmutableArray<ITypeSymbol> memberTypes)
   {
      var differences = new List<string>();

      // With a union member provider the compiler takes the case types, the creation members and the members for patterns from the provider.
      // Measured with the C# 15 compiler: a public constructor adds no case type then, and 'HasValue' and 'TryGetValue' of the type are not read.
      // Therefore ConversionFromValue, PublicConstructor, HasValue and TryGetValue are not listed for such a type.
      var hasUnionMemberProvider = type.HasUnionMemberProvider();

      if (!hasUnionMemberProvider)
      {
         // ConversionFromValue: the compiler adds its own implicit conversion from every case type.
         if (settings.ConversionFromValue != ConversionOperatorsGeneration.Implicit)
            differences.Add($"'{Constants.Attributes.Properties.CONVERSION_FROM_VALUE}' is '{settings.ConversionFromValue}' (the C# compiler adds an implicit conversion from every member type)");

         // PublicConstructor: the compiler takes the case types from the public constructors with one parameter that is passed by value or with 'in'.
         // Measured with the C# 15 compiler: a parameter with 'ref' or 'ref readonly' adds no case type.
         for (var i = 0; i < type.InstanceConstructors.Length; i++)
         {
            var ctor = type.InstanceConstructors[i];

            if (ctor.IsImplicitlyDeclared
                || ctor.DeclaredAccessibility != Accessibility.Public
                || ctor.Parameters.Length != 1
                || (ctor.Parameters[0].RefKind != RefKind.None && ctor.Parameters[0].RefKind != RefKind.In))
               continue;

            differences.Add($"the public constructor with the parameter type '{ctor.Parameters[0].Type.ToMinimallyQualifiedDisplayString()}' adds a case type that is no member type");
         }

         // HasValue and TryGetValue: the compiler reads 'HasValue' and calls 'TryGetValue' for patterns, also when the user wrote them.
         // Every type up to 'object' is checked on purpose, also when a nearer type declares a member 'HasValue' of another shape:
         // whether the compiler then reads the hidden property is not known, and a false warning is safer than a silent change of the patterns.
         // One difference is enough for 'HasValue', therefore the walk stops at the first matching property.
         var foundHasValue = false;

         for (var current = type; !foundHasValue && !ReferenceEquals(current, null) && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
         {
            var members = current.GetMembers(Constants.Members.HAS_VALUE);

            for (var i = 0; i < members.Length; i++)
            {
               if (members[i] is IPropertySymbol { IsStatic: false, DeclaredAccessibility: Accessibility.Public, Type.SpecialType: SpecialType.System_Boolean })
               {
                  differences.Add($"the property '{Constants.Members.HAS_VALUE}' of '{current.ToMinimallyQualifiedDisplayString()}' is read by the C# compiler for patterns");
                  foundHasValue = true;
                  break;
               }
            }
         }

         // TryGetValue: an override is skipped, because the method that it overrides is listed with its declaring type.
         for (var current = type; !ReferenceEquals(current, null) && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
         {
            var members = current.GetMembers(Constants.Methods.TRY_GET_VALUE);

            for (var i = 0; i < members.Length; i++)
            {
               if (members[i] is IMethodSymbol { IsStatic: false, IsOverride: false, DeclaredAccessibility: Accessibility.Public, IsGenericMethod: false, ReturnType.SpecialType: SpecialType.System_Boolean } method
                   && method.Parameters.Length == 1
                   && method.Parameters[0].RefKind == RefKind.Out)
               {
                  differences.Add($"the method '{Constants.Methods.TRY_GET_VALUE}(out {method.Parameters[0].Type.ToMinimallyQualifiedDisplayString()})' of '{current.ToMinimallyQualifiedDisplayString()}' has the shape that the C# compiler calls for patterns");
               }
            }
         }
      }

      // UnionMemberProvider
      if (hasUnionMemberProvider)
         differences.Add("the type implements its nested interface 'IUnionMembers' (the C# compiler takes the members of a C# union from it)");

      // StatelessNullable
      for (var i = 0; i < memberTypes.Length; i++)
      {
         if (settings.MemberTypeSettings[i].IsStateless && memberTypes[i] is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T })
            differences.Add($"'T{i + 1}IsStateless' is 'true' for '{memberTypes[i].ToMinimallyQualifiedDisplayString()}' (its value is always 'null')");
      }

      // StatelessTypeParameter: a stateless member of a type parameter that is constrained neither to a reference type nor to a value type.
      for (var i = 0; i < memberTypes.Length; i++)
      {
         if (settings.MemberTypeSettings[i].IsStateless && memberTypes[i] is ITypeParameterSymbol { IsValueType: false, IsReferenceType: false } typeParameter)
            differences.Add($"'T{i + 1}IsStateless' is 'true' for the type parameter '{typeParameter.Name}' (its value is 'null' for a reference type argument)");
      }

      return differences;
   }

   /// <summary>
   /// Lists every configuration of the ad hoc union that does not fit a C# 15 union (TTRESG086).
   /// The obstacles are independent of each other, and the order of the list is fixed.
   /// The comments name the checks of this method ('ConstructorAccessModifier', 'ValueMemberName', 'ValueMemberAccessModifier', 'SingleBackingFieldType', 'DuplicateMemberType', 'StatelessReferenceType'); the generator tests and the shared test rows ('CSharpUnionObstacleRows') use these names.
   /// The list ends with the differences of 'FindCSharpUnionSemanticDifferences'.
   /// The compilation of a generator contains no generated code, therefore every constructor and member that is found here is written by the user.
   /// </summary>
   private static List<string> FindCSharpUnionObstacles(
      INamedTypeSymbol type,
      AdHocUnionSettings settings,
      ImmutableArray<ITypeSymbol> memberTypes,
      ITypeSymbol? singleBackingFieldType)
   {
      var obstacles = new List<string>();

      // The compiler needs a public constructor per case type and a public property 'Value' of type 'object'.
      // ConstructorAccessModifier
      if (settings.ConstructorAccessModifier != UnionConstructorAccessModifier.Public)
         obstacles.Add($"'{Constants.Attributes.Properties.CONSTRUCTOR_ACCESS_MODIFIER}' is '{settings.ConstructorAccessModifier}' (a C# union needs public constructors)");

      // ValueMemberName
      if (settings.ValueMemberName != Constants.Members.VALUE)
         obstacles.Add($"'{Constants.Attributes.Properties.VALUE_MEMBER_NAME}' is '{settings.ValueMemberName}' (a C# union needs the public property '{Constants.Members.VALUE}' of type 'object')");

      // ValueMemberAccessModifier
      if (settings.ValueMemberAccessModifier != AccessModifier.Public)
         obstacles.Add($"'{Constants.Attributes.Properties.VALUE_MEMBER_ACCESS_MODIFIER}' is '{settings.ValueMemberAccessModifier}' (a C# union needs the public property '{Constants.Members.VALUE}' of type 'object')");

      // SingleBackingFieldType
      if (!ReferenceEquals(singleBackingFieldType, null))
         obstacles.Add($"'{Constants.Attributes.Properties.SINGLE_BACKING_FIELD_TYPE}' is '{singleBackingFieldType.ToMinimallyQualifiedDisplayString()}' (the property '{Constants.Members.VALUE}' of a C# union has the type 'object')");

      // DuplicateMemberType: a member type that occurs more than once.
      for (var i = 0; i < memberTypes.Length; i++)
      {
         if (IndexOfMemberType(memberTypes, memberTypes[i]) == i && IndexOfMemberType(memberTypes, memberTypes[i], i + 1) >= 0)
            obstacles.Add($"the member type '{memberTypes[i].ToMinimallyQualifiedDisplayString()}' occurs more than once (a duplicated member type has no public constructor)");
      }

      // StatelessReferenceType
      for (var i = 0; i < memberTypes.Length; i++)
      {
         if (settings.MemberTypeSettings[i].IsStateless && memberTypes[i].IsReferenceType)
            obstacles.Add($"'T{i + 1}IsStateless' is 'true' for the reference type '{memberTypes[i].ToMinimallyQualifiedDisplayString()}' (its value is always 'null')");
      }

      // The list ends with the differences of 'FindCSharpUnionSemanticDifferences'.
      obstacles.AddRange(FindCSharpUnionSemanticDifferences(type, settings, memberTypes));

      return obstacles;
   }

   private static int IndexOfMemberType(ImmutableArray<ITypeSymbol> memberTypes, ITypeSymbol memberType, int startIndex = 0)
   {
      for (var i = startIndex; i < memberTypes.Length; i++)
      {
         if (SymbolEqualityComparer.Default.Equals(memberTypes[i], memberType))
            return i;
      }

      return -1;
   }

   // The compilation of a generator contains no generated code, therefore every member that is found here is written by the user.
   private static bool DeclaresOrInheritsMember(INamedTypeSymbol type, string name)
   {
      for (var current = type; !ReferenceEquals(current, null) && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
      {
         if (!current.GetMembers(name).IsEmpty)
            return true;
      }

      return false;
   }

   /// <summary>
   /// Whether the value of another member can have the type of the member at <paramref name="index"/> at run time.
   /// A pattern of a C# 15 union matches by the runtime type of the value, and 'TryGetValue' must return the same result.
   /// The generated 'TryGetValue' compares the member index only. This comparison is correct only when no other member
   /// can hold a value of this type. Two types can share a value when an identity, reference, boxing or unboxing conversion
   /// exists between them (implicit or explicit), for example an interface and a type that implements it,
   /// a base class and a derived class, 'object' and every type, or the same type twice.
   /// </summary>
   private static bool CanBeValueOfOtherMember(
      CSharpCompilation compilation,
      ImmutableArray<ITypeSymbol> memberTypes,
      int index)
   {
      var type = GetNullableUnderlyingTypeOrSelf(memberTypes[index]);

      for (var i = 0; i < memberTypes.Length; i++)
      {
         if (i == index)
            continue;

         var conversion = compilation.ClassifyConversion(GetNullableUnderlyingTypeOrSelf(memberTypes[i]), type);

         if (conversion.IsIdentity || conversion.IsReference || conversion.IsBoxing || conversion.IsUnboxing)
            return true;
      }

      return false;
   }

   // The value of a member of type 'Nullable<T>' is 'null' or a 'T'.
   private static ITypeSymbol GetNullableUnderlyingTypeOrSelf(ITypeSymbol type)
   {
      return type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
                ? nullable.TypeArguments[0]
                : type;
   }

   private static SingleBackingFieldTypeInfo? NormalizeSingleBackingFieldType(
      GeneratorAttributeSyntaxContext context,
      ITypeSymbol? rawSingleBackingFieldType,
      INamedTypeSymbol type,
      out ITypeSymbol? resolvedSingleBackingFieldType)
   {
      SingleBackingFieldTypeInfo? singleBackingFieldTypeInfo = null;
      resolvedSingleBackingFieldType = null;

      if (ReferenceEquals(rawSingleBackingFieldType, null))
         return singleBackingFieldTypeInfo;

      var resolved = rawSingleBackingFieldType;

      if (!type.TypeParameters.IsDefaultOrEmpty)
      {
         var (r, _) = rawSingleBackingFieldType.ResolveTypeParamRefs(type.TypeParameters, context.SemanticModel.Compilation);
         resolved = r;
      }

      // Normalize typeof(object) to "not set" so the existing UseSingleBackingField=true
      // code path is preserved byte-for-byte.
      if (resolved.SpecialType != SpecialType.System_Object)
      {
         resolvedSingleBackingFieldType = resolved;
         singleBackingFieldTypeInfo = new SingleBackingFieldTypeInfo(
            resolved.ToFullyQualifiedDisplayString(),
            resolved.IsReferenceType,
            resolved is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T });
      }

      return singleBackingFieldTypeInfo;
   }

   private void InitializeUnionTypeGeneration(
      IncrementalGeneratorInitializationContext context,
      IncrementalValuesProvider<AdHocUnionSourceGenState> validStates,
      IncrementalValueProvider<GeneratorOptions> options)
   {
      var unionTypes = validStates
                       .Collect()
                       .Select(static (states, _) => states.IsDefaultOrEmpty
                                                        ? ImmutableArray<AdHocUnionSourceGenState>.Empty
                                                        : states.Distinct(TypeOnlyComparer.Instance))
                       .WithComparer(SetComparer<AdHocUnionSourceGenState>.Instance)
                       .SelectMany((states, _) => states);

      context.RegisterSourceOutput(unionTypes.Combine(options), (ctx, tuple) => GenerateCode(ctx, tuple.Left, tuple.Right, AdHocUnionCodeGeneratorFactory.Instance));
   }

   private void InitializeExceptionReporting(
      IncrementalGeneratorInitializationContext context,
      IncrementalValuesProvider<SourceGenContext> unionTypeOrException)
   {
      var exceptions = unionTypeOrException.SelectMany(static (state, _) => state.Exception is not null
                                                                               ? [state.Exception.Value]
                                                                               : ImmutableArray<SourceGenException>.Empty);
      context.RegisterSourceOutput(exceptions, ReportException);
   }

   private void InitializeDiagnosticReporting(
      IncrementalGeneratorInitializationContext context,
      IncrementalValuesProvider<SourceGenContext> unionTypeOrException)
   {
      var diagnostics = unionTypeOrException.SelectMany(static (state, _) =>
      {
         if (!state.Diagnostic.HasValue && !state.CSharpUnionDiagnostic.HasValue)
            return ImmutableArray<SourceGenDiagnostic>.Empty;

         var builder = ImmutableArray.CreateBuilder<SourceGenDiagnostic>(2);

         if (state.Diagnostic.HasValue)
            builder.Add(state.Diagnostic.Value);

         if (state.CSharpUnionDiagnostic.HasValue)
            builder.Add(state.CSharpUnionDiagnostic.Value);

         return builder.ToImmutable();
      });
      context.RegisterSourceOutput(diagnostics, ReportDiagnostic);
   }

   private readonly record struct SourceGenContext(
      AdHocUnionSourceGenState? ValidState,
      SourceGenException? Exception,
      SourceGenDiagnostic? Diagnostic,
      SourceGenDiagnostic? CSharpUnionDiagnostic)
   {
      public static implicit operator SourceGenContext(AdHocUnionSourceGenState state)
      {
         return new SourceGenContext(state, null, null, null);
      }

      public static implicit operator SourceGenContext(SourceGenException exception)
      {
         return new SourceGenContext(null, exception, null, null);
      }

      public static implicit operator SourceGenContext(SourceGenDiagnostic diagnostic)
      {
         return new SourceGenContext(null, null, diagnostic, null);
      }
   }
}
