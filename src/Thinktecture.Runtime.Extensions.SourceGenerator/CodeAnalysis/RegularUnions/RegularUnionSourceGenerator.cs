using System.Text;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Thinktecture.CodeAnalysis.RegularUnions;

[Generator]
public sealed class RegularUnionSourceGenerator() : ThinktectureSourceGeneratorBase(25_000), IIncrementalGenerator
{
   // The tracking name of stage 1 of the discovery of outside cases (one syntax summary per syntax tree).
   public const string TREE_SUMMARY_TRACKING_NAME = "RegularUnion-TreeSummary";

   public void Initialize(IncrementalGeneratorInitializationContext context)
   {
      var options = GetGeneratorOptions(context);

      SetupLogger(context, options);

      var regularUnions = context.SyntaxProvider
                                 .ForAttributeWithMetadataName(Constants.Attributes.Union.FULL_NAME_REGULAR,
                                                               IsCandidate,
                                                               GetSourceGenContextOrNull);
      var unions = context.SyntaxProvider
                          .ForAttributeWithMetadataName(Constants.Attributes.Union.FULL_NAME,
                                                        IsCandidate,
                                                        GetSourceGenContextOrNull);

      // Stage 1: one summary per syntax tree. After an edit, only the summary of the edited tree is created again.
      var summaries = context.CompilationProvider
                             .SelectMany(static (compilation, _) => compilation.SyntaxTrees)
                             .Select(static (tree, cancellationToken) => RegularUnionSyntaxTreeSummary.Create(tree, cancellationToken))
                             .WithTrackingName(TREE_SUMMARY_TRACKING_NAME)
                             .Collect();

      // Stage 2: candidates by name.
      var candidates = summaries.Combine(GetSeeds(regularUnions).Collect())
                                .Combine(GetSeeds(unions).Collect())
                                .Select(static (tuple, cancellationToken) => RegularUnionCaseDiscovery.FindCandidates(tuple.Left.Left,
                                                                                                                     tuple.Left.Right.AddRange(tuple.Right),
                                                                                                                     cancellationToken));

      // Stage 3: confirmation with the compilation, and the results of the unions with outside cases.
      // The input contains the compilation, so this step runs on every edit. The comparers keep the following steps cached.
      var discoveryResults = candidates.Combine(context.CompilationProvider)
                                       .Select((tuple, cancellationToken) => DiscoverOutsideCases(tuple.Left, tuple.Right, cancellationToken))
                                       .WithComparer(DiscoveryResultsComparer.Instance);

      var discoveredKeys = discoveryResults.Select(static (results, _) => GetKeys(results))
                                           .WithComparer(KeysComparer.Instance);

      InitializeOutputs(context, options, WithoutDiscoveredUnions(regularUnions, discoveredKeys));
      InitializeOutputs(context, options, WithoutDiscoveredUnions(unions, discoveredKeys));
      InitializeOutputs(context, options, discoveryResults.SelectMany(static (results, _) => GetContexts(results)));
   }

   private static IncrementalValuesProvider<RegularUnionDiscoverySeed> GetSeeds(IncrementalValuesProvider<AttributeTransformResult> results)
   {
      return results.SelectMany(static (result, _) => !ReferenceEquals(result.Seed, null)
                                                         ? [result.Seed]
                                                         : ImmutableArray<RegularUnionDiscoverySeed>.Empty);
   }

   // A union with a confirmed outside case gets its result from the discovery, so its result of the attribute pipeline is dropped.
   private static IncrementalValuesProvider<SourceGenContext> WithoutDiscoveredUnions(
      IncrementalValuesProvider<AttributeTransformResult> results,
      IncrementalValueProvider<ImmutableArray<string>> discoveredKeys)
   {
      return results.Combine(discoveredKeys)
                    .SelectMany(static (tuple, _) => tuple.Left.Context.HasValue && !IsDiscovered(tuple.Left.Key, tuple.Right)
                                                        ? [tuple.Left.Context.Value]
                                                        : ImmutableArray<SourceGenContext>.Empty);
   }

   private static bool IsDiscovered(string? key, ImmutableArray<string> discoveredKeys)
   {
      return !ReferenceEquals(key, null) && !discoveredKeys.IsDefaultOrEmpty && discoveredKeys.Contains(key);
   }

   private static ImmutableArray<string> GetKeys(ImmutableArray<DiscoveryResult> results)
   {
      if (results.IsDefaultOrEmpty)
         return ImmutableArray<string>.Empty;

      var keys = ImmutableArray.CreateBuilder<string>(results.Length);

      for (var i = 0; i < results.Length; i++)
      {
         keys.Add(results[i].Key);
      }

      return keys.MoveToImmutable();
   }

   private static ImmutableArray<SourceGenContext> GetContexts(ImmutableArray<DiscoveryResult> results)
   {
      if (results.IsDefaultOrEmpty)
         return ImmutableArray<SourceGenContext>.Empty;

      ImmutableArray<SourceGenContext>.Builder? contexts = null;

      for (var i = 0; i < results.Length; i++)
      {
         var sourceGenContext = results[i].Context;

         if (sourceGenContext.HasValue)
            (contexts ??= ImmutableArray.CreateBuilder<SourceGenContext>(results.Length)).Add(sourceGenContext.Value);
      }

      return contexts?.ToImmutable() ?? ImmutableArray<SourceGenContext>.Empty;
   }

   private void InitializeOutputs(
      IncrementalGeneratorInitializationContext context,
      IncrementalValueProvider<GeneratorOptions> options,
      IncrementalValuesProvider<SourceGenContext> unionTypeOrError)
   {
      var validStates = unionTypeOrError.SelectMany(static (state, _) => !ReferenceEquals(state.ValidState, null)
                                                                            ? [state.ValidState]
                                                                            : ImmutableArray<RegularUnionSourceGenState>.Empty);

      InitializeUnionTypeGeneration(context, validStates, options);

      InitializeDiagnosticReporting(context, unionTypeOrError);
      InitializeExceptionReporting(context, unionTypeOrError);
   }

   private bool IsCandidate(SyntaxNode syntaxNode, CancellationToken cancellationToken)
   {
      try
      {
         return syntaxNode is ClassDeclarationSyntax or RecordDeclarationSyntax;
      }
      catch (Exception ex)
      {
         Logger.LogError("Error during checking whether a syntax node is a discriminated union candidate", exception: ex);
         return false;
      }
   }

   private AttributeTransformResult GetSourceGenContextOrNull(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
   {
      var tds = (TypeDeclarationSyntax)context.TargetNode;
      string? key = null;
      RegularUnionDiscoverySeed? seed = null;

      try
      {
         var type = (INamedTypeSymbol)context.TargetSymbol;

         if (type.TypeKind == TypeKind.Error)
            return default;

         key = type.ToFullyQualifiedDisplayString();

         if (context.Attributes.IsDefaultOrEmpty)
            return default;

         if (context.Attributes.Length > 1)
            return new AttributeTransformResult(new SourceGenDiagnostic(tds, DiagnosticsDescriptors.TypeMustNotHaveMoveThanOneDiscriminatedUnionAttribute, [type.ToMinimallyQualifiedDisplayString()]), key, null);

         var attributeType = context.Attributes[0].AttributeClass;

         if (ReferenceEquals(attributeType, null))
            return new AttributeTransformResult(new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringCodeAnalysis, [type.ToMinimallyQualifiedDisplayString(), "Could not resolve discriminated union attribute type"]), key, null);

         if (attributeType.TypeKind == TypeKind.Error)
            return new AttributeTransformResult(new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringCodeAnalysis, [type.ToMinimallyQualifiedDisplayString(), "UnionAttribute type has TypeKind=Error"]), key, null);

         if (attributeType.Arity != 0)
            return new AttributeTransformResult(new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringCodeAnalysis, [type.ToMinimallyQualifiedDisplayString(), "UnionAttribute must not have generic arguments"]), key, null);

         // 'UnionAttribute' and 'RegularUnionAttribute' on one type: each attribute has its own pipeline, and two
         // outputs for one type have the same hint name, which fails the whole generator. Therefore neither pipeline
         // emits code, and only the pipeline of 'RegularUnionAttribute' reports the error.
         if (HasOtherRegularUnionAttribute(type, attributeType))
         {
            return attributeType.Name == Constants.Attributes.Union.NAME_REGULAR
                      ? new AttributeTransformResult(new SourceGenDiagnostic(tds, DiagnosticsDescriptors.TypeMustNotHaveMoveThanOneDiscriminatedUnionAttribute, [type.ToMinimallyQualifiedDisplayString()]), key, null)
                      : default;
         }

         var compilation = context.SemanticModel.Compilation;
         seed = CreateSeedOrNull(type, key, compilation, cancellationToken);
         var sourceGenContext = CreateSourceGenContext(type, context.Attributes[0], tds, compilation, [], cancellationToken);

         return new AttributeTransformResult(sourceGenContext, key, seed);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
         throw;
      }
      catch (Exception ex)
      {
         // The seed is kept: the nested cases alone can fail (for example a nested case that derives from an outside intermediate),
         // and the discovery then builds the state from all cases and replaces this exception.
         return new AttributeTransformResult(new SourceGenException("Error during extraction of relevant information out of semantic model for generation of a discriminated union", ex, tds), key, seed);
      }
   }

   // Only a closed, non-generic union gets a seed. The discovery of outside cases runs for the seeded unions only.
   private static RegularUnionDiscoverySeed? CreateSeedOrNull(
      INamedTypeSymbol type,
      string key,
      Compilation compilation,
      CancellationToken cancellationToken)
   {
      if (type.IsGenericType || !type.IsClosedRegularUnion(compilation.SupportsClosedTypes(), cancellationToken))
         return null;

      var derivedTypeInfos = type.FindDerivedInnerTypes();
      var nestedTypeNames = ImmutableArray.CreateBuilder<string>(derivedTypeInfos.Count);

      for (var i = 0; i < derivedTypeInfos.Count; i++)
      {
         nestedTypeNames.Add(derivedTypeInfos[i].Type.Name);
      }

      return new RegularUnionDiscoverySeed(key, type.Name, nestedTypeNames.MoveToImmutable());
   }

   private ImmutableArray<DiscoveryResult> DiscoverOutsideCases(
      RegularUnionCaseCandidates candidates,
      Compilation compilation,
      CancellationToken cancellationToken)
   {
      if (candidates.Candidates.IsDefaultOrEmpty)
         return ImmutableArray<DiscoveryResult>.Empty;

      Dictionary<INamedTypeSymbol, List<INamedTypeSymbol>> outsideCasesPerUnion;

      try
      {
         outsideCasesPerUnion = RegularUnionCaseDiscovery.FindOutsideCases(candidates, compilation, cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
         throw;
      }
      catch (Exception ex)
      {
         Logger.LogError("Error during the discovery of the cases of regular unions outside the union types", exception: ex);
         return ImmutableArray<DiscoveryResult>.Empty;
      }

      if (outsideCasesPerUnion.Count == 0)
         return ImmutableArray<DiscoveryResult>.Empty;

      var results = new List<DiscoveryResult>(outsideCasesPerUnion.Count);

      foreach (var kvp in outsideCasesPerUnion)
      {
         var type = kvp.Key;
         var attribute = FindRegularUnionAttribute(type);

         if (ReferenceEquals(attribute, null))
            continue;

         // The declaration that carries the attribute, so that a diagnostic has the same location as in the attribute pipeline.
         var tds = attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).FirstAncestorOrSelf<TypeDeclarationSyntax>();

         if (ReferenceEquals(tds, null))
            continue;

         SourceGenContext? sourceGenContext;

         try
         {
            sourceGenContext = CreateSourceGenContext(type, attribute, tds, compilation, kvp.Value, cancellationToken);
         }
         catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
         {
            throw;
         }
         catch (Exception ex)
         {
            sourceGenContext = new SourceGenException("Error during extraction of relevant information out of semantic model for generation of a discriminated union", ex, tds);
         }

         results.Add(new DiscoveryResult(type.ToFullyQualifiedDisplayString(), sourceGenContext));
      }

      results.Sort(static (x, y) => String.CompareOrdinal(x.Key, y.Key));

      return [.. results];
   }

   private static AttributeData? FindRegularUnionAttribute(INamedTypeSymbol type)
   {
      var attributes = type.GetAttributes();

      for (var i = 0; i < attributes.Length; i++)
      {
         if (attributes[i].AttributeClass.IsRegularUnionAttribute())
            return attributes[i];
      }

      return null;
   }

   // Builds the state from all cases: the nested cases in the order of 'FindDerivedInnerTypes', then the outside cases sorted ordinally
   // by their fully qualified name. Returns null when no part is generated.
   private static SourceGenContext? CreateSourceGenContext(
      INamedTypeSymbol type,
      AttributeData attribute,
      TypeDeclarationSyntax tds,
      Compilation compilation,
      List<INamedTypeSymbol> outsideCases,
      CancellationToken cancellationToken)
   {
      var derivedTypeInfos = type.FindDerivedInnerTypes();
      var cases = new List<(INamedTypeSymbol Type, INamedTypeSymbol TypeDef)>(derivedTypeInfos.Count + outsideCases.Count);

      for (var i = 0; i < derivedTypeInfos.Count; i++)
      {
         var derivedTypeInfo = derivedTypeInfos[i];

         if (derivedTypeInfo.Type.Arity != 0)
            return null; // Analyzer emits DiagnosticsDescriptors.UnionDerivedTypesMustNotBeGeneric

         cases.Add((derivedTypeInfo.Type, derivedTypeInfo.TypeDef));
      }

      if (outsideCases.Count > 0)
      {
         var sortedOutsideCases = outsideCases.Select(static t => (Type: t, Name: t.ToFullyQualifiedDisplayString()))
                                              .OrderBy(static t => t.Name, StringComparer.Ordinal)
                                              .ToList();

         for (var i = 0; i < sortedOutsideCases.Count; i++)
         {
            var outsideCase = sortedOutsideCases[i].Type;

            // The analyzer reports a generic outside case and a file-local outside case.
            if (outsideCase.IsGenericType || outsideCase.IsFileLocalOrNestedInFileLocalType())
               return null;

            cases.Add((outsideCase, outsideCase.GetGenericTypeDefinition()));
         }
      }

      if (cases.Count == 0)
         return null;

      var factory = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation);

      if (ReferenceEquals(factory, null))
         return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringCodeAnalysis, [type.ToMinimallyQualifiedDisplayString(), "Could not fetch type information for code generation of a discriminated union"]);

      var supportsClosedTypes = compilation.SupportsClosedTypes();
      var containingTypes = type.GetContainingTypes(cancellationToken);
      var derivedTypes = ImmutableArray.CreateBuilder<RegularUnionTypeMemberState>(cases.Count);
      var singleArgCtorsPerType = GetSingleArgumentConstructors(factory, cases);

      for (var i = 0; i < cases.Count; i++)
      {
         var (caseType, caseTypeDef) = cases[i];

         if (ReferenceEquals(caseType.BaseType, null))
            return new SourceGenDiagnostic(tds, DiagnosticsDescriptors.ErrorDuringCodeAnalysis, [type.ToMinimallyQualifiedDisplayString(), $"Inner union type '{caseType.ToFullyQualifiedDisplayString()}' has no base type"]);

         var unionPrefixLength = caseType.IsNestedIn(type) ? containingTypes.Length + 1 : 0;
         var isAbstractByGeneratedPart = IsAbstractByGeneratedPart(caseType, cases, supportsClosedTypes, cancellationToken);

         derivedTypes.Add(new RegularUnionTypeMemberState(caseType,
                                                          caseType.GetContainingTypes(cancellationToken),
                                                          caseTypeDef,
                                                          singleArgCtorsPerType[i],
                                                          unionPrefixLength,
                                                          isAbstractByGeneratedPart));
      }

      var switchMapOverloads = GetSwitchMapOverloads(type);
      var settings = new RegularUnionSettings(attribute, switchMapOverloads);

      var state = new RegularUnionSourceGenState(type,
                                                 containingTypes,
                                                 derivedTypes.MoveToImmutable(),
                                                 settings,
                                                 supportsClosedTypes,
                                                 outsideCases.Count > 0);

      var duplicate = RegularUnionCodeGenerator.FindDuplicateParameterName(state, new StringBuilder());

      if (duplicate.HasValue)
      {
         return new SourceGenDiagnostic(tds,
                                        DiagnosticsDescriptors.RegularUnionCasesHaveSameParameterName,
                                        [type.ToMinimallyQualifiedDisplayString(), duplicate.Value.FirstCase, duplicate.Value.SecondCase, duplicate.Value.ParameterName]);
      }

      return state;
   }

   // A case with its own regular union attribute and without 'abstract' or 'closed' is made abstract by its own generated part
   // when it has nested subtypes, or when it is a closed union and another case derives from it without being nested in it.
   private static bool IsAbstractByGeneratedPart(
      INamedTypeSymbol caseType,
      List<(INamedTypeSymbol Type, INamedTypeSymbol TypeDef)> cases,
      bool supportsClosedTypes,
      CancellationToken cancellationToken)
   {
      if (caseType.IsAbstract || !caseType.HasRegularUnionAttribute())
         return false;

      if (caseType.FindDerivedInnerTypes().Count > 0)
         return true;

      if (!caseType.IsClosedRegularUnion(supportsClosedTypes, cancellationToken))
         return false;

      var baseType = (caseType, caseType.GetGenericTypeDefinition());

      for (var i = 0; i < cases.Count; i++)
      {
         var otherCase = cases[i].Type;

         if (!SymbolEqualityComparer.Default.Equals(otherCase, caseType)
             && otherCase.IsDerivedFrom(baseType)
             && !otherCase.IsNestedIn(caseType))
            return true;
      }

      return false;
   }

   private static bool HasOtherRegularUnionAttribute(INamedTypeSymbol type, INamedTypeSymbol attributeType)
   {
      var attributes = type.GetAttributes();

      for (var i = 0; i < attributes.Length; i++)
      {
         var attributeClass = attributes[i].AttributeClass;

         if (attributeClass.IsRegularUnionAttribute() && attributeClass?.Name != attributeType.Name)
            return true;
      }

      return false;
   }

   private static List<ImmutableArray<DefaultMemberState>> GetSingleArgumentConstructors(
      TypedMemberStateFactory factory,
      List<(INamedTypeSymbol Type, INamedTypeSymbol TypeDef)> cases)
   {
      var (typeInfoCtors, foundArgTypes) = GetTypeInfoCtors(cases);

      // Remove duplicates
      var statesPerTypeInfo = new List<ImmutableArray<DefaultMemberState>>(typeInfoCtors.Count);

      for (var i = 0; i < typeInfoCtors.Count; i++)
      {
         var paramPerCtors = typeInfoCtors[i];

         ImmutableArray<DefaultMemberState>.Builder? states = null;

         for (var j = 0; j < paramPerCtors.Length; j++)
         {
            var ctorParam = paramPerCtors[j];
            var foundParam = foundArgTypes.First(p => SymbolEqualityComparer.Default.Equals(p.Type, ctorParam.Type));

            if (foundParam.Counter != 1)
               continue;

            var parameterState = new DefaultMemberState(factory.Create(ctorParam.Type), ctorParam.Name, ArgumentName.Create(ctorParam.Name));

            (states ??= ImmutableArray.CreateBuilder<DefaultMemberState>()).Add(parameterState);
         }

         statesPerTypeInfo.Add(states?.DrainToImmutable() ?? []);
      }

      return statesPerTypeInfo;
   }

   private static (IReadOnlyList<ImmutableArray<IParameterSymbol>> TypeInfoCtors, IReadOnlyList<(ITypeSymbol Type, int Counter)> ArgTypes) GetTypeInfoCtors(
      List<(INamedTypeSymbol Type, INamedTypeSymbol TypeDef)> cases)
   {
      var typeInfoCtors = new List<ImmutableArray<IParameterSymbol>>(cases.Count);
      var argTypes = new List<(ITypeSymbol Type, int Counter)>();

      for (var i = 0; i < cases.Count; i++)
      {
         var parameters = GetSingleArgumentConstructors(cases[i].Type);

         if (parameters.IsDefaultOrEmpty)
         {
            typeInfoCtors.Add([]);
            continue;
         }

         typeInfoCtors.Add(parameters);

         for (var j = 0; j < parameters.Length; j++)
         {
            var parameter = parameters[j];
            var foundParamIndex = argTypes.FindIndex(p => SymbolEqualityComparer.Default.Equals(p.Type, parameter.Type));

            if (foundParamIndex < 0)
            {
               argTypes.Add((parameter.Type, 1));
            }
            else
            {
               var foundParam = argTypes[foundParamIndex];
               argTypes[foundParamIndex] = (foundParam.Type, foundParam.Counter + 1);
            }
         }
      }

      return (typeInfoCtors, argTypes);
   }

   private static ImmutableArray<IParameterSymbol> GetSingleArgumentConstructors(
      INamedTypeSymbol caseType)
   {
      var ctors = caseType.Constructors;

      if (ctors.IsDefaultOrEmpty)
         return ImmutableArray<IParameterSymbol>.Empty;

      IParameterSymbol? first = null;
      ImmutableArray<IParameterSymbol>.Builder? builder = null;

      for (var i = 0; i < ctors.Length; i++)
      {
         var ctor = ctors[i];

         if (ctor.DeclaredAccessibility != Accessibility.Public)
            continue;

         var parameters = ctor.Parameters;

         if (parameters.IsDefaultOrEmpty || parameters.Length != 1)
            continue;

         var parameterCandidate = parameters[0];

         // The conversion operator calls the constructor with a plain argument. 'ref' and 'out' require the
         // keyword at the call site, so such a constructor cannot be used. 'in' and 'ref readonly' can be
         // passed by value and stay eligible.
         if (parameterCandidate.RefKind is RefKind.Ref or RefKind.Out)
            continue;

         // Ignore copy/base/derived-type constructors
         if (SymbolEqualityComparer.Default.Equals(parameterCandidate.Type, caseType)
             || IsBaseTypeOf(parameterCandidate.Type, caseType)
             || IsBaseTypeOf(caseType, parameterCandidate.Type))
            continue;

         if (ReferenceEquals(first, null))
         {
            // Fast path: record the first valid parameter without allocating
            first = parameterCandidate;
         }
         else
         {
            // Second item: allocate a builder once and add both
            builder ??= ImmutableArray.CreateBuilder<IParameterSymbol>(2);

            if (builder.Count == 0)
               builder.Add(first);

            builder.Add(parameterCandidate);
         }
      }

      if (!ReferenceEquals(builder, null))
         return builder.DrainToImmutable();

      return !ReferenceEquals(first, null)
                ? [first] // Single-item, no builder allocation
                : ImmutableArray<IParameterSymbol>.Empty;
   }

   private static bool IsBaseTypeOf(ITypeSymbol type, ITypeSymbol potentialBaseType)
   {
      var baseType = type.BaseType;

      while (!ReferenceEquals(baseType, null))
      {
         if (SymbolEqualityComparer.Default.Equals(baseType, potentialBaseType))
            return true;

         baseType = baseType.BaseType;
      }

      return false;
   }

   private static ImmutableArray<RegularUnionSwitchMapOverload> GetSwitchMapOverloads(INamedTypeSymbol type)
   {
      var allAttributes = type.GetAttributes();

      if (allAttributes.IsDefaultOrEmpty)
         return [];

      ImmutableArray<RegularUnionSwitchMapOverload>.Builder? switchMapOverloads = null;

      for (var i = 0; i < allAttributes.Length; i++)
      {
         var attribute = allAttributes[i];

         if (attribute.AttributeClass?.IsUnionSwitchMapOverloadAttribute() != true)
            continue;

         var stopAtTypes = attribute.FindUnionSwitchMapOverloadStopAtTypes();

         if (stopAtTypes.Count > 0)
            (switchMapOverloads ??= ImmutableArray.CreateBuilder<RegularUnionSwitchMapOverload>(allAttributes.Length)).Add(new RegularUnionSwitchMapOverload(stopAtTypes));
      }

      return switchMapOverloads?.DrainToImmutable() ?? [];
   }

   private void InitializeUnionTypeGeneration(
      IncrementalGeneratorInitializationContext context,
      IncrementalValuesProvider<RegularUnionSourceGenState> validStates,
      IncrementalValueProvider<GeneratorOptions> options)
   {
      var unionTypes = validStates
                       .Collect()
                       .Select(static (states, _) => states.IsDefaultOrEmpty
                                                        ? ImmutableArray<RegularUnionSourceGenState>.Empty
                                                        : states.Distinct(TypeOnlyComparer.Instance))
                       .WithComparer(SetComparer<RegularUnionSourceGenState>.Instance)
                       .SelectMany((states, _) => states);

      context.RegisterSourceOutput(unionTypes.Combine(options), (ctx, tuple) => GenerateCode(ctx, tuple.Left, tuple.Right, RegularUnionCodeGeneratorFactory.Instance));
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
      RegularUnionSourceGenState? ValidState,
      SourceGenException? Exception,
      SourceGenDiagnostic? Diagnostic)
   {
      public static implicit operator SourceGenContext(RegularUnionSourceGenState state)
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

   // The result of the attribute transform: the context as before, the key of the union (TypeFullyQualified) and the seed of the discovery.
   private readonly record struct AttributeTransformResult(
      SourceGenContext? Context,
      string? Key,
      RegularUnionDiscoverySeed? Seed);

   // The result of the discovery for one union with at least one confirmed outside case. A null context means "no part".
   private readonly record struct DiscoveryResult(
      string Key,
      SourceGenContext? Context);

   // Compares by value: keys, states and diagnostics with their own equality, exceptions by message, type and location.
   private sealed class DiscoveryResultsComparer : IEqualityComparer<ImmutableArray<DiscoveryResult>>
   {
      public static readonly DiscoveryResultsComparer Instance = new();

      public bool Equals(ImmutableArray<DiscoveryResult> x, ImmutableArray<DiscoveryResult> y)
      {
         if (x.IsDefaultOrEmpty)
            return y.IsDefaultOrEmpty;

         if (y.IsDefaultOrEmpty || x.Length != y.Length)
            return false;

         for (var i = 0; i < x.Length; i++)
         {
            if (x[i].Key != y[i].Key || !ContextEquals(x[i].Context, y[i].Context))
               return false;
         }

         return true;
      }

      public int GetHashCode(ImmutableArray<DiscoveryResult> obj)
      {
         if (obj.IsDefaultOrEmpty)
            return 0;

         var hashCode = 0;

         for (var i = 0; i < obj.Length; i++)
         {
            hashCode = unchecked(hashCode * 397) ^ obj[i].Key.GetHashCode();
         }

         return hashCode;
      }

      private static bool ContextEquals(SourceGenContext? x, SourceGenContext? y)
      {
         if (!x.HasValue)
            return !y.HasValue;

         if (!y.HasValue)
            return false;

         var left = x.Value;
         var right = y.Value;

         return Object.Equals(left.ValidState, right.ValidState)
                && Nullable.Equals(left.Diagnostic, right.Diagnostic)
                && ExceptionEquals(left.Exception, right.Exception);
      }

      private static bool ExceptionEquals(SourceGenException? x, SourceGenException? y)
      {
         if (!x.HasValue)
            return !y.HasValue;

         if (!y.HasValue)
            return false;

         var left = x.Value;
         var right = y.Value;

         return left.Message == right.Message
                && left.Exception.GetType() == right.Exception.GetType()
                && left.Exception.Message == right.Exception.Message
                && ReferenceEquals(left.Node.SyntaxTree, right.Node.SyntaxTree)
                && left.Node.Span == right.Node.Span;
      }
   }

   private sealed class KeysComparer : IEqualityComparer<ImmutableArray<string>>
   {
      public static readonly KeysComparer Instance = new();

      public bool Equals(ImmutableArray<string> x, ImmutableArray<string> y)
      {
         if (x.IsDefaultOrEmpty)
            return y.IsDefaultOrEmpty;

         return !y.IsDefaultOrEmpty && x.SequenceEqual(y, StringComparer.Ordinal);
      }

      public int GetHashCode(ImmutableArray<string> obj)
      {
         return obj.ComputeHashCode(StringComparer.Ordinal);
      }
   }
}
