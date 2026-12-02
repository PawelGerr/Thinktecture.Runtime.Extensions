using System.Text;

namespace Thinktecture.CodeAnalysis.RegularUnions;

public sealed class RegularUnionCodeGenerator : CodeGeneratorBase
{
   public override string CodeGeneratorName => "RegularUnion-CodeGenerator";
   public override string FileNameSuffix => ".RegularUnion";

   private readonly RegularUnionSourceGenState _state;
   private readonly StringBuilder _sb;
   private readonly IReadOnlyList<TypeMember> _typeMembers;
   private readonly IReadOnlyList<TypeMember> _allOrderedTypeMembers;

   // The fixed Switch/Map parameters ('default' for partial overloads and the state parameter for with-state
   // overloads) must not collide with a per-type parameter whose name renders to the same identifier (e.g. a
   // derived type whose argument name renders to "default" or "state"), which would otherwise produce CS0100.
   private readonly string _switchMapStateArgumentName;
   private readonly string _switchMapDefaultArgumentName;

   // The switch bodies declare a pattern local ('case <Type> value:') that is forwarded to the callbacks. It must
   // not collide with a per-type callback parameter whose name renders to "value" (e.g. a derived type named 'Value'
   // whose argument name renders to "value"), which would otherwise produce CS0136.
   private readonly string _switchMapValueLocalName;

   // Switch and Map take every derived type as a delegate parameter, so they must not be more accessible than the
   // least accessible derived type. A public method with an internal parameter type produces CS0051.
   private readonly IReadOnlyList<Accessibility> _memberAccessibilities;

   public RegularUnionCodeGenerator(
      RegularUnionSourceGenState state,
      StringBuilder sb)
   {
      _state = state;
      _sb = sb;

      var allTypeMembers = OrderTypeMembers(state, _sb);
      allTypeMembers.Reverse();
      _allOrderedTypeMembers = allTypeMembers;
      _typeMembers = allTypeMembers.Where(t => !t.State.IsAbstract).ToList();
      _memberAccessibilities = _typeMembers.Select(t => t.State.DeclaredAccessibility).ToList();

      // TypeMember.ArgumentName is the raw identifier that is emitted verbatim (escaped with '@'), so it is
      // already the effective parameter name; no additional rendering is required.
      var memberArgumentNames = new HashSet<string>(StringComparer.Ordinal);

      foreach (var member in _allOrderedTypeMembers)
      {
         memberArgumentNames.Add(member.ArgumentName);
      }

      _switchMapStateArgumentName = StringBuilderExtensions.MakeNonCollidingParameterName(_state.Settings.SwitchMapStateParameterName, memberArgumentNames);

      var namesTakenByDefault = new HashSet<string>(memberArgumentNames, StringComparer.Ordinal) { _switchMapStateArgumentName };
      _switchMapDefaultArgumentName = StringBuilderExtensions.MakeNonCollidingParameterName("default", namesTakenByDefault);

      var namesTakenByValue = new HashSet<string>(memberArgumentNames, StringComparer.Ordinal) { _switchMapStateArgumentName, _switchMapDefaultArgumentName };
      _switchMapValueLocalName = StringBuilderExtensions.MakeNonCollidingParameterName("value", namesTakenByValue);
   }

   private List<TypeMember> OrderTypeMembers(
      RegularUnionSourceGenState state,
      StringBuilder sb)
   {
      var typeMembers = new List<TypeMember>();
      var unsortedTypeMembers = new List<RegularUnionTypeMemberState>();

      // Reversed for-loop because whole collection will be reversed again by the caller
      for (var i = _state.TypeMembers.Length - 1; i >= 0; i--)
      {
         var typeMember = _state.TypeMembers[i];

         if (typeMember.BaseTypeDefinitionFullyQualified == state.TypeDefinitionFullyQualified)
         {
            typeMembers.Add(MakeTypeMember(typeMember, null, sb));
         }
         else
         {
            unsortedTypeMembers.Add(typeMember);
         }
      }

      while (unsortedTypeMembers.Count > 0)
      {
         var numberOfUnsorted = unsortedTypeMembers.Count;

         for (var i = unsortedTypeMembers.Count - 1; i >= 0; i--)
         {
            var unsortedTypeMember = unsortedTypeMembers[i];

            for (var j = typeMembers.Count - 1; j >= 0; j--)
            {
               var typeMember = typeMembers[j];

               if (typeMember.State.TypeDefinitionFullyQualified != unsortedTypeMember.BaseTypeDefinitionFullyQualified)
                  continue;

               var derivedType = MakeTypeMember(unsortedTypeMember, typeMember, sb);
               typeMember.DerivedTypes.Add(derivedType);
               typeMembers.Add(derivedType);
               unsortedTypeMembers.RemoveAt(i);
               break;
            }
         }

         if (numberOfUnsorted == unsortedTypeMembers.Count)
            throw new InvalidOperationException($"Could not sort union type members of '{_state.TypeFullyQualified}' according their inheritance hierarchy.");
      }

      return typeMembers;
   }

   private TypeMember MakeTypeMember(
      RegularUnionTypeMemberState typeMember,
      TypeMember? baseType,
      StringBuilder sb)
   {
      var skipLevels = _state.Settings.NestedUnionParameterNames == NestedUnionParameterNameGeneration.Simple
                          ? typeMember.ContainingTypes.Length
                          : typeMember.UnionPrefixLength;

      var argName = typeMember.ContainingTypes
                              .MakeFullyQualifiedArgumentName(typeMember.Name, skipLevels, sb);

      return new TypeMember(typeMember, argName, baseType, []);
   }

   public override void Generate(CancellationToken cancellationToken)
   {
      _sb.AppendLine(GENERATED_CODE_PREFIX);

      var hasNamespace = !ReferenceEquals(_state.Namespace, null);

      if (hasNamespace)
      {
         _sb.Append(@"
namespace ").Append(_state.Namespace).Append(@";
");
      }

      _sb.RenderContainingTypesStart(_state.ContainingTypes);

      GenerateUnion(cancellationToken);

      _sb.RenderContainingTypesEnd(_state.ContainingTypes).Append(@"
");
   }

   private void GenerateUnion(CancellationToken cancellationToken)
   {
      _sb.Append(@"
[global::System.Diagnostics.CodeAnalysis.SuppressMessage(""ThinktectureRuntimeExtensionsAnalyzer"", ""TTRESG1000:Internal Thinktecture.Runtime.Extensions API usage"")]
").Append(_state.IsAbstract ? "" : _state.IsClosedSupported ? "closed " : "abstract ").Append("partial ").AppendTypeKind(_state).Append(" ").Append(_state.Name).AppendGenericTypeParameters(_state).Append(@" :
   global::Thinktecture.Internal.IMetadataOwner
{
   ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
   [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
   [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
   static global::Thinktecture.Internal.Metadata global::Thinktecture.Internal.IMetadataOwner.Metadata { get; }
      = new global::Thinktecture.Internal.Metadata.RegularUnion(typeof(").AppendTypeFullyQualified(_state).Append(@"))
      {
         TypeMembers = new global::System.Collections.Generic.List<global::System.Type>
                       {").AppendTypeMembers(_state.TypeMembers).Append(@"
                       }
                       .AsReadOnly()
      };");

      if (!_state.HasNonDefaultConstructor)
      {
         _sb.Append(@"

   ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
   [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
   ").Append(_state.HasOutsideCases ? "private protected " : "private ").Append(_state.Name).Append(@"()
   {
   }");
      }

      cancellationToken.ThrowIfCancellationRequested();

      foreach (var signatures in GetSwitchMapSignatures())
      {
         var typeMembers = signatures.TypeMembers;

         if (signatures.Switch)
         {
            GenerateSwitchForAction(false, false, typeMembers);

            if (signatures.SwitchPartially)
               GenerateSwitchForAction(false, true, typeMembers);

            GenerateSwitchForAction(true, false, typeMembers);

            if (signatures.SwitchPartially)
               GenerateSwitchForAction(true, true, typeMembers);

            GenerateSwitchForFunc(false, false, typeMembers);

            if (signatures.SwitchPartially)
               GenerateSwitchForFunc(false, true, typeMembers);

            GenerateSwitchForFunc(true, false, typeMembers);

            if (signatures.SwitchPartially)
               GenerateSwitchForFunc(true, true, typeMembers);
         }

         if (signatures.Map)
            GenerateMap(false, typeMembers);

         if (signatures.MapPartially)
            GenerateMap(true, typeMembers);
      }

      GenerateConversionsFromValue();

      _sb.Append(@"
}");
   }

   // Decides per member list which Switch/Map methods are emitted. 'GenerateUnion' and 'FindDuplicateParameterName' both read this result,
   // so that the check of the parameter names and the emission cannot differ.
   private List<SwitchMapSignatures> GetSwitchMapSignatures()
   {
      var typeMembersToProcess = _state.Settings.SwitchMapOverloads
                                       .Select(FilterTypeMembersForOverload)
                                       .Prepend(_typeMembers)
                                       .Distinct(TypeMembersEqualityComparer.Instance);

      var mapParameterCounts = new HashSet<int>();
      var mapPartiallyParameterCounts = new HashSet<int>();
      var signatures = new List<SwitchMapSignatures>();

      foreach (var typeMembers in typeMembersToProcess)
      {
         if (typeMembers.Count <= 0)
            continue;

         var generateSwitch = _state.Settings.SwitchMethods != SwitchMapMethodsGeneration.None;
         var generateSwitchPartially = _state.Settings.SwitchMethods == SwitchMapMethodsGeneration.DefaultWithPartialOverloads;

         // All parameters of 'Map' have the type 'TResult', so two overloads with the same number of parameters are the same method (CS0111).
         var generateMap = _state.Settings.MapMethods != SwitchMapMethodsGeneration.None
                           && mapParameterCounts.Add(GetCaseMembers(typeMembers).Count);
         var generateMapPartially = _state.Settings.MapMethods == SwitchMapMethodsGeneration.DefaultWithPartialOverloads
                                    && mapPartiallyParameterCounts.Add(typeMembers.Count);

         signatures.Add(new SwitchMapSignatures(typeMembers, generateSwitch, generateSwitchPartially, generateMap, generateMapPartially));
      }

      return signatures;
   }

   /// <summary>
   /// Returns the first two cases that get the same parameter name in one emitted Switch/Map signature, or <c>null</c>.
   /// The two cases are fully qualified without <c>global::</c> and in the order of <see cref="RegularUnionSourceGenState.TypeMembers"/>.
   /// </summary>
   public static (string FirstCase, string SecondCase, string ParameterName)? FindDuplicateParameterName(
      RegularUnionSourceGenState state,
      StringBuilder sb)
   {
      return new RegularUnionCodeGenerator(state, sb).FindDuplicateParameterName();
   }

   private (string FirstCase, string SecondCase, string ParameterName)? FindDuplicateParameterName()
   {
      foreach (var signatures in GetSwitchMapSignatures())
      {
         // The full overloads have one parameter per 'case', the partial overloads one parameter per member of the list.
         if (signatures.Switch || signatures.Map)
         {
            var duplicate = FindDuplicateParameterName(GetCaseMembers(signatures.TypeMembers));

            if (duplicate.HasValue)
               return duplicate;
         }

         if (signatures.SwitchPartially || signatures.MapPartially)
         {
            var duplicate = FindDuplicateParameterName(signatures.TypeMembers);

            if (duplicate.HasValue)
               return duplicate;
         }
      }

      return null;
   }

   private (string FirstCase, string SecondCase, string ParameterName)? FindDuplicateParameterName(IReadOnlyList<TypeMember> typeMembers)
   {
      var membersByName = new Dictionary<string, TypeMember>(StringComparer.Ordinal);

      for (var i = 0; i < typeMembers.Count; i++)
      {
         var typeMember = typeMembers[i];

         if (!membersByName.TryGetValue(typeMember.ArgumentName, out var otherMember))
         {
            membersByName.Add(typeMember.ArgumentName, typeMember);
            continue;
         }

         var (first, second) = _state.TypeMembers.IndexOf(otherMember.State) <= _state.TypeMembers.IndexOf(typeMember.State)
                                  ? (otherMember, typeMember)
                                  : (typeMember, otherMember);

         return (RemoveGlobalPrefix(first.State.TypeFullyQualified), RemoveGlobalPrefix(second.State.TypeFullyQualified), typeMember.ArgumentName);
      }

      return null;
   }

   private static string RemoveGlobalPrefix(string typeFullyQualified)
   {
      const string globalPrefix = "global::";

      return typeFullyQualified.StartsWith(globalPrefix, StringComparison.Ordinal)
                ? typeFullyQualified.Substring(globalPrefix.Length)
                : typeFullyQualified;
   }

   private void GenerateConversionsFromValue()
   {
      if (_state.Settings.ConversionFromValue == ConversionOperatorsGeneration.None)
         return;

      for (var i = 0; i < _state.TypeMembers.Length; i++)
      {
         var memberType = _state.TypeMembers[i];

         if (memberType.IsInterface
             || memberType.SpecialType == SpecialType.System_Object
             || memberType.IsAbstract
             || memberType.HasRequiredMembers)
            continue;

         for (var j = 0; j < memberType.UniqueSingleArgumentConstructors.Length; j++)
         {
            var ctorArg = memberType.UniqueSingleArgumentConstructors[j];

            if (ctorArg.IsInterface || ctorArg.SpecialType == SpecialType.System_Object)
               continue;

            _sb.Append(@"

   /// <summary>
   /// ").Append(_state.Settings.ConversionFromValue == ConversionOperatorsGeneration.Implicit ? "Implicit" : "Explicit").Append(" conversion from type ").AppendMemberTypeForXmlComment(ctorArg).Append(@".
   /// </summary>
   /// <param name=""").AppendArgumentName(ctorArg.ArgumentName).Append(@""">Value to convert from.</param>
   /// <returns>A new instance of ").AppendTypeFullyQualifiedForXmlComment(memberType).Append(@" converted from <paramref name=""").AppendArgumentName(ctorArg.ArgumentName).Append(@"""/>.</returns>
   ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
   [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
   public static ").AppendConversionOperator(_state.Settings.ConversionFromValue).Append(" operator ").AppendTypeFullyQualified(_state).Append("(").AppendTypeFullyQualified(ctorArg).Append(" ").AppendEscaped(ctorArg.ArgumentName).Append(@")
   {
      return new ").AppendTypeFullyQualified(memberType).Append("(").AppendEscaped(ctorArg.ArgumentName).Append(@");
   }");
         }
      }
   }

   private void GenerateSwitchForAction(bool withState, bool isPartially, IReadOnlyList<TypeMember> typeMembers)
   {
      var caseMembers = GetCaseMembers(typeMembers);

      // A full overload has one parameter per 'case'. A partial overload keeps the parameter of a nested union as the fallback for its cases.
      if (!isPartially)
         typeMembers = caseMembers;

      _sb.Append(@"

#pragma warning disable CS0436 // InstantHandleAttribute may come from a different assembly
   /// <summary>
   /// Executes an action depending on the current type.
   /// </summary>");

      if (withState)
      {
         _sb.Append(@"
   /// <param name=""").Append(_switchMapStateArgumentName).Append(@""">State to be passed to the callbacks.</param>");
      }

      if (isPartially)
      {
         _sb.Append(@"
   /// <param name=""").Append(_switchMapDefaultArgumentName).Append(@""">The action to execute if no type-specific action is provided.</param>");
      }

      for (var i = 0; i < typeMembers.Count; i++)
      {
         var typeMember = typeMembers[i];

         _sb.Append(@"
   /// <param name=""").Append(typeMember.ArgumentName).Append(@""">The action to execute if the current type is ").AppendTypeFullyQualifiedForXmlComment(typeMember.State).Append(".</param>");
      }

      _sb.Append(@"
   ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
   [global::System.Diagnostics.DebuggerStepThroughAttribute]
   ").RenderLeastAccessibility(_memberAccessibilities).Append(" void ").Append(isPartially ? Constants.Methods.SWITCH_PARTIALLY : Constants.Methods.SWITCH);

      if (withState)
      {
         _sb.Append(@"<TState>(
      TState ").AppendEscaped(_switchMapStateArgumentName).Append(",");
      }
      else
      {
         _sb.Append("(");
      }

      if (isPartially)
      {
         _sb.Append(@"
      [global::JetBrains.Annotations.InstantHandleAttribute] global::System.Action<");

         if (withState)
            _sb.Append("TState, ");

         _sb.AppendTypeFullyQualified(_state).Append(">? @").Append(_switchMapDefaultArgumentName).Append(" = null,");
      }

      for (var i = 0; i < typeMembers.Count; i++)
      {
         var memberType = typeMembers[i];

         if (i != 0)
            _sb.Append(",");

         _sb.Append(@"
      [global::JetBrains.Annotations.InstantHandleAttribute] global::System.Action<");

         if (withState)
            _sb.Append("TState, ");

         _sb.AppendTypeFullyQualified(memberType.State).Append(">");

         if (isPartially)
            _sb.Append('?');

         _sb.Append(' ').AppendEscaped(memberType.ArgumentName);

         if (isPartially)
            _sb.Append(" = null");
      }

      _sb.Append(")");

      if (withState)
      {
         _sb.Append(@"
		where TState : allows ref struct");
      }

      _sb.Append(@"
   {");

      GenerateIndexBasedActionSwitchBody(withState, isPartially, caseMembers);

      _sb.Append(@"
   }
#pragma warning restore CS0436 // InstantHandleAttribute may come from a different assembly");
   }

   private void GenerateIndexBasedActionSwitchBody(bool withState, bool isPartially, IReadOnlyList<TypeMember> typeMembers)
   {
      _sb.Append(@"
      switch (this)
      {");

      for (var i = 0; i < typeMembers.Count; i++)
      {
         var typeMember = typeMembers[i];

         _sb.Append(@"
         case ").AppendTypeFullyQualified(typeMember.State).Append(' ').Append(_switchMapValueLocalName).Append(":");

         if (isPartially)
         {
            _sb.Append(@"
            if (!global::System.Object.ReferenceEquals(").AppendEscaped(typeMember.ArgumentName).Append(@", null))
            {
               ").AppendEscaped(typeMember.ArgumentName).Append("(");

            if (withState)
               _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");

            _sb.Append(_switchMapValueLocalName).Append(@");
               return;
            }
");
            GenerateBaseTypeActionChecks(typeMember, withState);

            _sb.Append(@"
            break;");
         }
         else
         {
            _sb.Append(@"
            ").AppendEscaped(typeMember.ArgumentName).Append("(");

            if (withState)
               _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");

            _sb.Append(_switchMapValueLocalName).Append(@");
            return;");
         }
      }

      _sb.Append(@"
         default:
            throw new global::System.InvalidOperationException($""Unexpected type '{this.GetType().FullName}'."");
      }");

      if (isPartially)
      {
         _sb.Append(@"

      @").Append(_switchMapDefaultArgumentName).Append("?.Invoke(");

         if (withState)
            _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");

         _sb.Append("this);");
      }
   }

   private void GenerateSwitchForFunc(bool withState, bool isPartially, IReadOnlyList<TypeMember> typeMembers)
   {
      var caseMembers = GetCaseMembers(typeMembers);

      // A full overload has one parameter per 'case'. A partial overload keeps the parameter of a nested union as the fallback for its cases.
      if (!isPartially)
         typeMembers = caseMembers;

      _sb.Append(@"

#pragma warning disable CS0436 // InstantHandleAttribute may come from a different assembly
   /// <summary>
   /// Executes a function depending on the current type.
   /// </summary>");

      if (withState)
      {
         _sb.Append(@"
   /// <param name=""").Append(_switchMapStateArgumentName).Append(@""">State to be passed to the callbacks.</param>");
      }

      if (isPartially)
      {
         _sb.Append(@"
   /// <param name=""").Append(_switchMapDefaultArgumentName).Append(@""">The function to execute if no type-specific action is provided.</param>");
      }

      for (var i = 0; i < typeMembers.Count; i++)
      {
         var typeMember = typeMembers[i];

         _sb.Append(@"
   /// <param name=""").Append(typeMember.ArgumentName).Append(@""">The function to execute if the current type is ").AppendTypeFullyQualifiedForXmlComment(typeMember.State).Append(".</param>");
      }

      _sb.Append(@"
   ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
   [global::System.Diagnostics.DebuggerStepThroughAttribute]
   ").RenderLeastAccessibility(_memberAccessibilities).Append(" TResult ").Append(isPartially ? Constants.Methods.SWITCH_PARTIALLY : Constants.Methods.SWITCH);

      if (withState)
      {
         _sb.Append(@"<TState, TResult>(
      TState ").AppendEscaped(_switchMapStateArgumentName).Append(",");
      }
      else
      {
         _sb.Append("<TResult>(");
      }

      if (isPartially)
      {
         _sb.Append(@"
      [global::JetBrains.Annotations.InstantHandleAttribute] global::System.Func<");

         if (withState)
            _sb.Append("TState, ");

         _sb.AppendTypeFullyQualified(_state).Append(", TResult> @").Append(_switchMapDefaultArgumentName).Append(",");
      }

      for (var i = 0; i < typeMembers.Count; i++)
      {
         var memberType = typeMembers[i];

         if (i != 0)
            _sb.Append(",");

         _sb.Append(@"
      [global::JetBrains.Annotations.InstantHandleAttribute] global::System.Func<");

         if (withState)
            _sb.Append("TState, ");

         _sb.AppendTypeFullyQualified(memberType.State).Append(", TResult>");

         if (isPartially)
            _sb.Append('?');

         _sb.Append(' ').AppendEscaped(memberType.ArgumentName);

         if (isPartially)
            _sb.Append(" = null");
      }

      _sb.Append(@")
		where TResult : allows ref struct");

      if (withState)
      {
         _sb.Append(@"
		where TState : allows ref struct");
      }

      _sb.Append(@"
   {");

      GenerateIndexBasedFuncSwitchBody(withState, isPartially, caseMembers);

      _sb.Append(@"
   }
#pragma warning restore CS0436 // InstantHandleAttribute may come from a different assembly");
   }

   private void GenerateIndexBasedFuncSwitchBody(bool withState, bool isPartially, IReadOnlyList<TypeMember> typeMembers)
   {
      _sb.Append(@"
      switch (this)
      {");

      for (var i = 0; i < typeMembers.Count; i++)
      {
         var typeMember = typeMembers[i];

         _sb.Append(@"
         case ").AppendTypeFullyQualified(typeMember.State).Append(' ').Append(_switchMapValueLocalName).Append(":");

         if (isPartially)
         {
            _sb.Append(@"
            if (!global::System.Object.ReferenceEquals(").AppendEscaped(typeMember.ArgumentName).Append(@", null))
            {
               return ").AppendEscaped(typeMember.ArgumentName).Append("(");

            if (withState)
               _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");

            _sb.Append(_switchMapValueLocalName).Append(@");
            }
");

            GenerateBaseTypeFuncChecks(typeMember, withState);

            _sb.Append(@"
            break;");
         }
         else
         {
            _sb.Append(@"
            return ").AppendEscaped(typeMember.ArgumentName).Append("(");

            if (withState)
               _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");

            _sb.Append(_switchMapValueLocalName).Append(");");
         }
      }

      _sb.Append(@"
         default:
            throw new global::System.InvalidOperationException($""Unexpected type '{this.GetType().FullName}'."");
      }");

      if (isPartially)
      {
         _sb.Append(@"

      return @").Append(_switchMapDefaultArgumentName).Append("(");

         if (withState)
            _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");

         _sb.Append("this);");
      }
   }

   private void GenerateMap(bool isPartially, IReadOnlyList<TypeMember> typeMembers)
   {
      var caseMembers = GetCaseMembers(typeMembers);

      // A full overload has one parameter per 'case'. A partial overload keeps the parameter of a nested union as the fallback for its cases.
      if (!isPartially)
         typeMembers = caseMembers;

      _sb.Append(@"

#pragma warning disable CS0108 // Map in nested union hides Map from base class
   /// <summary>
   /// Maps current instance to an instance of type <typeparamref name=""TResult""/>.
   /// </summary>");

      if (isPartially)
      {
         _sb.Append(@"
   /// <param name=""").Append(_switchMapDefaultArgumentName).Append(@""">The instance to return if no value is provided for the current type.</param>");
      }

      for (var i = 0; i < typeMembers.Count; i++)
      {
         var typeMember = typeMembers[i];

         _sb.Append(@"
   /// <param name=""").Append(typeMember.ArgumentName).Append(@""">The instance to return if the current type is ").AppendTypeFullyQualifiedForXmlComment(typeMember.State).Append(".</param>");
      }

      _sb.Append(@"
   ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
   [global::System.Diagnostics.DebuggerStepThroughAttribute]
   ").RenderLeastAccessibility(_memberAccessibilities).Append(" TResult ").Append(isPartially ? Constants.Methods.MAP_PARTIALLY : Constants.Methods.MAP).Append("<TResult>(");

      if (isPartially)
      {
         _sb.Append(@"
      TResult @").Append(_switchMapDefaultArgumentName).Append(",");
      }

      for (var i = 0; i < typeMembers.Count; i++)
      {
         if (i != 0)
            _sb.Append(",");

         _sb.Append(@"
      ");

         if (isPartially)
            _sb.Append("global::Thinktecture.Argument<");

         _sb.Append("TResult");

         if (isPartially)
            _sb.Append(">");

         _sb.Append(" ").AppendEscaped(typeMembers[i].ArgumentName);

         if (isPartially)
            _sb.Append(" = default");
      }

      _sb.Append(@")
		where TResult : allows ref struct
   {");

      GenerateIndexBasedMapSwitchBody(isPartially, caseMembers);

      _sb.Append(@"
   }
#pragma warning restore CS0108 // Map in nested union hides Map from base class");
   }

   private void GenerateIndexBasedMapSwitchBody(bool isPartially, IReadOnlyList<TypeMember> typeMembers)
   {
      _sb.Append(@"
      switch (this)
      {");

      for (var i = 0; i < typeMembers.Count; i++)
      {
         var typeMember = typeMembers[i];

         _sb.Append(@"
         case ").AppendTypeFullyQualified(typeMember.State).Append(":");

         if (isPartially)
         {
            _sb.Append(@"
               if (").AppendEscaped(typeMember.ArgumentName).Append(@".IsSet)
               {
                  return ").AppendEscaped(typeMember.ArgumentName).Append(@".Value;
               }
");

            GenerateBaseTypeMapChecks(typeMember);

            _sb.Append(@"
               break;");
         }
         else
         {
            _sb.Append(@"
               return ").AppendEscaped(typeMember.ArgumentName).Append(";");
         }
      }

      _sb.Append(@"
            default:
               throw new global::System.InvalidOperationException($""Unexpected type '{this.GetType().FullName}'."");
         }");

      if (isPartially)
      {
         _sb.Append(@"

         return @").Append(_switchMapDefaultArgumentName).Append(";");
      }
   }

   // A nested union that is abstract only through its own generated part has no instances of its own.
   // It gets a 'case' only when the overload stops at it, that is when none of its subtypes is part of the overload.
   private static List<TypeMember> GetCaseMembers(IReadOnlyList<TypeMember> typeMembers)
   {
      return typeMembers.Where(t => !t.State.IsAbstractByGeneratedPart || !HasDerivedTypeIn(t, typeMembers)).ToList();
   }

   private static bool HasDerivedTypeIn(TypeMember typeMember, IReadOnlyList<TypeMember> typeMembers)
   {
      for (var i = 0; i < typeMember.DerivedTypes.Count; i++)
      {
         var derivedType = typeMember.DerivedTypes[i];

         if (typeMembers.Contains(derivedType) || HasDerivedTypeIn(derivedType, typeMembers))
            return true;
      }

      return false;
   }

   private IReadOnlyList<TypeMember> FilterTypeMembersForOverload(RegularUnionSwitchMapOverload overload)
   {
      var typeMembers = _allOrderedTypeMembers.ToList();

      foreach (var stopType in overload.StopAtTypeNames)
      {
         var type = _allOrderedTypeMembers.FirstOrDefault(m => m.State.TypeDefinitionFullyQualified == stopType);

         // a) In case of open generics, which are not supported by C#
         // b) In case of a type that is not part of the union
         if (type == default)
            return [];

         RemoveDerivedTypes(typeMembers, type);
      }

      typeMembers.RemoveAll(t => t.State.IsAbstract && !overload.StopAtTypeNames.Contains(t.State.TypeDefinitionFullyQualified));

      return typeMembers;
   }

   private static void RemoveDerivedTypes(List<TypeMember> typeMembers, TypeMember stopType)
   {
      for (var i = 0; i < stopType.DerivedTypes.Count; i++)
      {
         var derivedType = stopType.DerivedTypes[i];
         typeMembers.Remove(derivedType);

         RemoveDerivedTypes(typeMembers, derivedType);
      }
   }

   private void GenerateBaseTypeActionChecks(TypeMember derivedType, bool withState)
   {
      var currentBaseType = derivedType.BaseType;

      while (currentBaseType != null)
      {
         if (!currentBaseType.State.IsAbstract)
         {
            _sb.Append(@"
            if (!global::System.Object.ReferenceEquals(").AppendEscaped(currentBaseType.ArgumentName).Append(@", null))
            {
               ").AppendEscaped(currentBaseType.ArgumentName).Append("(");

            if (withState)
            {
               _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");
            }

            _sb.Append(_switchMapValueLocalName).Append(@");
               return;
            }");
         }

         currentBaseType = currentBaseType.BaseType;
      }
   }

   private void GenerateBaseTypeFuncChecks(TypeMember derivedType, bool withState)
   {
      var currentBaseType = derivedType.BaseType;

      while (currentBaseType != null)
      {
         if (!currentBaseType.State.IsAbstract)
         {
            _sb.Append(@"
            if (!global::System.Object.ReferenceEquals(").AppendEscaped(currentBaseType.ArgumentName).Append(@", null))
            {
               return ").AppendEscaped(currentBaseType.ArgumentName).Append("(");

            if (withState)
            {
               _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");
            }

            _sb.Append(_switchMapValueLocalName).Append(@");
            }");
         }

         currentBaseType = currentBaseType.BaseType;
      }
   }

   private void GenerateBaseTypeMapChecks(TypeMember derivedType)
   {
      var currentBaseType = derivedType.BaseType;

      while (currentBaseType != null)
      {
         if (!currentBaseType.State.IsAbstract)
         {
            _sb.Append(@"
               if (").AppendEscaped(currentBaseType.ArgumentName).Append(@".IsSet)
               {
                  return ").AppendEscaped(currentBaseType.ArgumentName).Append(@".Value;
               }");
         }

         currentBaseType = currentBaseType.BaseType;
      }
   }

   private readonly record struct SwitchMapSignatures(
      IReadOnlyList<TypeMember> TypeMembers,
      bool Switch,
      bool SwitchPartially,
      bool Map,
      bool MapPartially);

   private sealed record TypeMember(
      RegularUnionTypeMemberState State,
      string ArgumentName,
      TypeMember? BaseType,
      List<TypeMember> DerivedTypes);

   private sealed class TypeMembersEqualityComparer : IEqualityComparer<IReadOnlyList<TypeMember>>
   {
      public static TypeMembersEqualityComparer Instance { get; } = new();

      public bool Equals(IReadOnlyList<TypeMember>? x, IReadOnlyList<TypeMember>? y)
      {
         if (ReferenceEquals(x, y))
            return true;

         if (ReferenceEquals(x, null) || ReferenceEquals(y, null))
            return false;

         return x.SequenceEqual(y, TypeMemberComparer.TypeMemberComparerInstance);
      }

      public int GetHashCode(IReadOnlyList<TypeMember>? obj)
      {
         return ReferenceEquals(obj, null) ? 0 : obj.ComputeHashCode(TypeMemberComparer.TypeMemberComparerInstance);
      }

      private sealed class TypeMemberComparer : IEqualityComparer<TypeMember>
      {
         public static readonly TypeMemberComparer TypeMemberComparerInstance = new();

         public bool Equals(TypeMember x, TypeMember y)
         {
            return x.State.TypeFullyQualified == y.State.TypeFullyQualified;
         }

         public int GetHashCode(TypeMember obj)
         {
            return obj.State.TypeFullyQualified.GetHashCode();
         }
      }
   }
}

file static class Extensions
{
   public static StringBuilder AppendTypeMembers(this StringBuilder sb, ImmutableArray<RegularUnionTypeMemberState> typeMembers)
   {
      for (var i = 0; i < typeMembers.Length; i++)
      {
         var member = typeMembers[i];

         if (i > 0)
            sb.Append(",");

         sb.Append(@"
                           typeof(").AppendTypeFullyQualified(member).Append(")");
      }

      return sb;
   }
}
