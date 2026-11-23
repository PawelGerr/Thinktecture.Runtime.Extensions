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
         var singleBackingFieldTypeInfo = NormalizeSingleBackingFieldType(context, rawSingleBackingFieldType, type);

         var settings = new AdHocUnionSettings(context.Attributes[0],
                                               memberTypeSymbols.Length,
                                               hasSingleBackingFieldType,
                                               singleBackingFieldTypeInfo);

         var memberTypeStates = ImmutableArray.CreateBuilder<AdHocUnionMemberTypeState>(memberTypeSymbols.Length);

         for (var i = 0; i < memberTypeSymbols.Length; i++)
         {
            var memberType = memberTypeSymbols[i];

            if (memberType.TypeKind == TypeKind.Error)
               return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringCodeAnalysis, [type.ToMinimallyQualifiedDisplayString(), $"The member type '{memberType.Name}' could not be resolved"]);

            var memberTypeSettings = settings.MemberTypeSettings[i];
            memberType = memberType.IsReferenceType && (memberTypeSettings.IsNullableReferenceType || memberTypeSettings.IsStateless)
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

            memberTypeStates.Add(new AdHocUnionMemberTypeState(name,
                                                               defaultName,
                                                               typeDuplicateCounter,
                                                               typeState,
                                                               memberTypeSettings));
         }

         var state = new AdHocUnionSourceGenState(type,
                                                  type.GetContainingTypes(cancellationToken),
                                                  memberTypeStates.DrainToImmutable(),
                                                  settings,
                                                  attributeInfo);

         if (warning is not null)
            return new SourceGenContext(state, null, warning);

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

   private static SingleBackingFieldTypeInfo? NormalizeSingleBackingFieldType(
      GeneratorAttributeSyntaxContext context,
      ITypeSymbol? rawSingleBackingFieldType,
      INamedTypeSymbol type)
   {
      SingleBackingFieldTypeInfo? singleBackingFieldTypeInfo = null;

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
      var exceptions = unionTypeOrException.SelectMany(static (state, _) => state.Diagnostic is not null
                                                                               ? [state.Diagnostic.Value]
                                                                               : ImmutableArray<SourceGenDiagnostic>.Empty);
      context.RegisterSourceOutput(exceptions, ReportDiagnostic);
   }

   private readonly record struct SourceGenContext(
      AdHocUnionSourceGenState? ValidState,
      SourceGenException? Exception,
      SourceGenDiagnostic? Diagnostic)
   {
      public static implicit operator SourceGenContext(AdHocUnionSourceGenState state)
      {
         return new SourceGenContext(state, null, null);
      }

      public static implicit operator SourceGenContext(SourceGenException exception)
      {
         return new SourceGenContext(null, exception, null);
      }

      public static implicit operator SourceGenContext(SourceGenDiagnostic diagnostic)
      {
         return new SourceGenContext(null, null, diagnostic);
      }
   }
}
