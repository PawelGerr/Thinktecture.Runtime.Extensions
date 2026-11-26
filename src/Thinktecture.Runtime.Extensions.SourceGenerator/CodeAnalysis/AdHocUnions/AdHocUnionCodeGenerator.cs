using System.Text;

namespace Thinktecture.CodeAnalysis.AdHocUnions;

public sealed class AdHocUnionCodeGenerator : CodeGeneratorBase
{
   public override string CodeGeneratorName => "AdHocUnion-CodeGenerator";
   public override string FileNameSuffix => ".AdHocUnion";

   private readonly AdHocUnionSourceGenState _state;
   private readonly StringBuilder _sb;
   private readonly bool _useSharedObjectForRefTypes;
   private readonly bool _needsFactoryMethods;

   // When true, the discriminator '_valueIndex' is 0-based (T1 == 0) so that 'default(TUnion)' represents the
   // first member. Otherwise it is 1-based with 0 acting as the "uninitialized" sentinel that the members throw on.
   private readonly bool _firstMemberIsDefault;

   // The fixed Switch/Map parameters ('default' for partial overloads and the state parameter for with-state
   // overloads) must not collide with a per-member parameter whose name renders to the same identifier (e.g. a
   // member named "Default" or "State"), which would otherwise produce CS0100 in the generated signature.
   private readonly string _switchMapStateArgumentName;
   private readonly string _switchMapDefaultArgumentName;

   public AdHocUnionCodeGenerator(
      AdHocUnionSourceGenState state,
      StringBuilder sb)
   {
      _state = state;
      _sb = sb;
      _firstMemberIsDefault = state.Settings.DefaultValueHandling == UnionDefaultValueHandling.MapToFirstMember;
      _useSharedObjectForRefTypes = state.Settings.UseSingleBackingField
                                    || _state.MemberTypes.Where(t => t.IsReferenceType && !t.IsTypeParameter && t.DeclaresTypedStorage(_state)).Select(t => t.TypeFullyQualified).Count() >= 2;
      _needsFactoryMethods = state.Settings.FactoryMethodGeneration switch
      {
         FactoryMethodGeneration.Always => true,
         FactoryMethodGeneration.None => false,
         _ => state.MemberTypes.Any(m => m.IsTypeParameter
                                         || m.TypeDuplicateCounter != 0
                                         || m.IsInterface
                                         || m.SpecialType == SpecialType.System_Object)
      };

      var memberArgumentNames = new HashSet<string>(StringComparer.Ordinal);

      foreach (var member in _state.MemberTypes)
      {
         memberArgumentNames.Add(StringBuilderExtensions.RenderArgumentName(member.ArgumentName));
      }

      _switchMapStateArgumentName = StringBuilderExtensions.MakeNonCollidingParameterName(_state.Settings.SwitchMapStateParameterName, memberArgumentNames);

      var namesTakenByDefault = new HashSet<string>(memberArgumentNames, StringComparer.Ordinal) { _switchMapStateArgumentName };
      _switchMapDefaultArgumentName = StringBuilderExtensions.MakeNonCollidingParameterName("default", namesTakenByDefault);
   }

   public override void Generate(CancellationToken cancellationToken)
   {
      _sb.AppendLine(GENERATED_CODE_PREFIX);

      var hasNamespace = !ReferenceEquals(_state.Namespace, null);

      if (hasNamespace)
      {
         _sb.Append(@"
namespace ").Append(_state.Namespace).Append(@"
{");
      }

      _sb.RenderContainingTypesStart(_state.ContainingTypes);

      GenerateUnion(cancellationToken);

      _sb.RenderContainingTypesEnd(_state.ContainingTypes);

      if (hasNamespace)
      {
         _sb.Append(@"
}");
      }

      _sb.Append(@"
");
   }

   private void GenerateUnion(CancellationToken cancellationToken)
   {
      _sb.GenerateStructLayoutAttributeIfRequired(_state.IsReferenceType, _state.AttributeInfo.HasStructLayoutAttribute);

      if (_state.EmitCompilerUnionAttribute)
      {
         _sb.Append(@"
   [global::").Append(Constants.CompilerSupportTypes.UNION_ATTRIBUTE).Append("]");
      }

      _sb.Append(@"
   [global::System.Diagnostics.CodeAnalysis.SuppressMessage(""ThinktectureRuntimeExtensionsAnalyzer"", ""TTRESG1000:Internal Thinktecture.Runtime.Extensions API usage"")]
   ").Append(_state.IsReferenceType ? "sealed " : "readonly ").Append("partial ").AppendTypeKind(_state).Append(" ").Append(_state.Name).AppendGenericTypeParameters(_state).Append(" :");

      if (!_state.IsRefStruct && !_state.Settings.SkipEqualityComparison)
      {
         _sb.Append(@"
      global::System.IEquatable<").AppendTypeFullyQualified(_state).Append(@">,
      global::System.Numerics.IEqualityOperators<").AppendTypeFullyQualified(_state).Append(", ").AppendTypeFullyQualified(_state).Append(", bool>,");
      }

      if (_state.DisallowsDefaultValue)
      {
         _sb.Append(@"
      global::Thinktecture.IDisallowDefaultValue,");
      }

      var singleBackingFieldType = _state.Settings.SingleBackingFieldType?.FullyQualified;
      var valueType = !ReferenceEquals(singleBackingFieldType, null)
                         ? singleBackingFieldType + (_state.SingleBackingFieldNeedsNullableAnnotation() ? "?" : null)
                         : "object" + (_state.HasNullableMemberTypes() ? "?" : null);

      // A type with 'System.Runtime.CompilerServices.UnionAttribute' is a C# 15 union. For such a type the compiler takes
      // the null state of the value property from the member types and not from the declared type of the property.
      // A type parameter member without a 'notnull' constraint then makes the value "maybe null" (CS8603),
      // although the property is declared as non-nullable. The generator does not read that attribute,
      // so the suppression is emitted for every union with a type parameter member.
      var valueNullSuppression = !valueType.EndsWith("?", StringComparison.Ordinal) && _state.MemberTypes.Any(static m => m.IsTypeParameter) ? "!" : null;

      _sb.Append(@"
      global::Thinktecture.Internal.IMetadataOwner
   {
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
      static global::Thinktecture.Internal.Metadata global::Thinktecture.Internal.IMetadataOwner.Metadata { get; }
         = new global::Thinktecture.Internal.Metadata.AdHocUnion(typeof(").AppendTypeFullyQualified(_state).Append(@"))
      {
         MemberTypes = new global::System.Collections.Generic.List<global::System.Type>
                       {").AppendMemberTypes(_state.MemberTypes).Append(@"
                       }
                       .AsReadOnly(),");

      if (_state.IsRefStruct)
      {
         // Ref structs cannot be boxed and cannot appear in expression trees, so all three
         // value-accessor members are emitted as throw-based stubs using object-typed delegates.
         _sb.Append(@"
         ConvertToValue = static object? (object _) => throw new global::System.NotSupportedException(""Value accessor is not supported for ref struct unions.""),
         ConvertToValueExpression = global::System.Linq.Expressions.Expression.Lambda(
                                       global::System.Linq.Expressions.Expression.Throw(
                                          global::System.Linq.Expressions.Expression.New(typeof(global::System.NotSupportedException)),
                                          typeof(object)),
                                       global::System.Linq.Expressions.Expression.Parameter(typeof(object), ""_"")),
         GetValue = static object? (object _) => throw new global::System.NotSupportedException(""Value accessor is not supported for ref struct unions."")");
      }
      else
      {
         _sb.Append(@"
         ConvertToValue = static ").Append(valueType).Append(" (").AppendTypeFullyQualified(_state).Append(@" item) => item.").Append(_state.Settings.ValueMemberName).Append(valueNullSuppression).Append(@",
         ConvertToValueExpression = static ").Append(valueType).Append(" (").AppendTypeFullyQualified(_state).Append(@" item) => item.").Append(_state.Settings.ValueMemberName).Append(valueNullSuppression).Append(@",
         GetValue = static object? (object item) => ((").AppendTypeFullyQualified(_state).Append(@")item).").Append(_state.Settings.ValueMemberName);
      }

      _sb.Append(@"
      };

      private readonly int _valueIndex;
"); // index is 1-based

      GenerateMemberTypeFieldsAndProps();
      GenerateGetMemberTypeName();
      GenerateRawValueGetter();
      GenerateNonBoxingAccessMembers();
      GenerateConstructors();
      GenerateFactoryMethods();

      cancellationToken.ThrowIfCancellationRequested();

      if (_state.Settings.SwitchMethods != SwitchMapMethodsGeneration.None)
      {
         GenerateSwitchForAction(false, false);

         if (_state.Settings.SwitchMethods == SwitchMapMethodsGeneration.DefaultWithPartialOverloads)
            GenerateSwitchForAction(false, true);

         GenerateSwitchForAction(true, false);

         if (_state.Settings.SwitchMethods == SwitchMapMethodsGeneration.DefaultWithPartialOverloads)
            GenerateSwitchForAction(true, true);

         GenerateSwitchForFunc(false, false);

         if (_state.Settings.SwitchMethods == SwitchMapMethodsGeneration.DefaultWithPartialOverloads)
            GenerateSwitchForFunc(false, true);

         GenerateSwitchForFunc(true, false);

         if (_state.Settings.SwitchMethods == SwitchMapMethodsGeneration.DefaultWithPartialOverloads)
            GenerateSwitchForFunc(true, true);
      }

      if (_state.Settings.MapMethods != SwitchMapMethodsGeneration.None)
      {
         GenerateMap(false);

         if (_state.Settings.MapMethods == SwitchMapMethodsGeneration.DefaultWithPartialOverloads)
            GenerateMap(true);
      }

      GenerateConversionsFromValue();
      GenerateConversionsToValue();

      if (!_state.Settings.SkipEqualityComparison)
      {
         GenerateEqualityOperators();
         GenerateEquals();
         GenerateGetHashCode();
      }

      if (!_state.Settings.SkipToString)
         GenerateToString();

      GenerateNormalizePartialDeclarations();

      _sb.Append(@"
   }");
   }

   private void GenerateNormalizePartialDeclarations()
   {
      foreach (var memberType in _state.MemberTypes)
      {
         if (memberType.Setting.IsStateless)
            continue;

         // No call site: with FactoryMethodGeneration = None and TypeDuplicateCounter != 0,
         // no factory is generated and the indexed ctor is private. Skip the declaration.
         if (!_needsFactoryMethods && memberType.TypeDuplicateCounter != 0)
            continue;

         _sb.Append(@"

      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      static partial void ").Append(Constants.Methods.NORMALIZE).Append(memberType.Name).Append("(ref ").AppendTypeFullyQualified(memberType).Append(" ").AppendEscaped(memberType.ArgumentName).Append(");");
      }
   }

   private void GenerateFactoryMethods()
   {
      if (!_needsFactoryMethods)
         return;

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         GenerateFactoryMethod(_state.MemberTypes[i], i);
      }
   }

   private void GenerateConversionsFromValue()
   {
      if (_state.Settings.ConversionFromValue == ConversionOperatorsGeneration.None)
         return;

      foreach (var memberType in _state.MemberTypes)
      {
         if (memberType.IsInterface
             || memberType.SpecialType == SpecialType.System_Object
             || memberType.TypeDuplicateCounter != 0
             || memberType.IsTypeParameter)
            continue;

         _sb.Append(@"

      /// <summary>
      /// ").Append(_state.Settings.ConversionFromValue == ConversionOperatorsGeneration.Implicit ? "Implicit" : "Explicit").Append(" conversion from type ").AppendMemberTypeForXmlComment(memberType).Append(@".
      /// </summary>
      /// <param name=""").AppendArgumentName(memberType.ArgumentName).Append(@""">Value to convert from.</param>
      /// <returns>A new instance of ").AppendTypeForXmlComment(_state).Append(@" converted from <paramref name=""").AppendArgumentName(memberType.ArgumentName).Append(@"""/>.</returns>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public static ").AppendConversionOperator(_state.Settings.ConversionFromValue).Append(" operator ").AppendTypeFullyQualified(_state).Append("(").AppendTypeFullyQualified(memberType).Append(" ").AppendEscaped(memberType.ArgumentName).Append(@")
      {
         return new ").AppendTypeFullyQualified(_state).Append("(").AppendEscaped(memberType.ArgumentName).Append(@");
      }");
      }
   }

   private void GenerateFactoryMethod(AdHocUnionMemberTypeState memberType, int memberIndex)
   {
      _sb.Append(@"

      /// <summary>
      /// Creates a new instance of ").AppendTypeForXmlComment(_state).Append(" from a value of type ").AppendMemberTypeForXmlComment(memberType).Append(@".
      /// </summary>");

      if (!memberType.Setting.IsStateless)
      {
         _sb.Append(@"
      /// <param name=""").AppendArgumentName(memberType.ArgumentName).Append(@""">Value to create a new instance for.</param>");
      }

      _sb.Append(@"
      /// <returns>A new instance of ").AppendTypeForXmlComment(_state).Append(@".</returns>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      ").AppendAccessModifier(_state.Settings.ConstructorAccessModifier).Append(" static ").AppendTypeFullyQualified(_state).Append(" Create").Append(memberType.Name).Append("(");

      if (!memberType.Setting.IsStateless)
      {
         _sb.AppendTypeFullyQualified(memberType).Append(" ").AppendEscaped(memberType.ArgumentName);
      }

      _sb.Append(@")
      {");

      if (memberType.TypeDuplicateCounter != 0 && !memberType.Setting.IsStateless)
      {
         _sb.Append(@"
         ").Append(Constants.Methods.NORMALIZE).Append(memberType.Name).Append("(ref ").AppendEscaped(memberType.ArgumentName).Append(");");
      }

      _sb.Append(@"
         return new ").AppendTypeFullyQualified(_state).Append("(");

      if (memberType.Setting.IsStateless)
      {
         _sb.Append("default(").AppendTypeFullyQualified(memberType).Append(")");
      }
      else
      {
         _sb.AppendEscaped(memberType.ArgumentName);
      }

      if (memberType.TypeDuplicateCounter != 0)
      {
         _sb.Append(", ").Append(MemberIndex(memberIndex));
      }

      _sb.Append(@");
      }");
   }

   private void GenerateConversionsToValue()
   {
      if (_state.Settings.ConversionToValue == ConversionOperatorsGeneration.None)
         return;

      foreach (var memberType in _state.MemberTypes)
      {
         if (memberType.IsInterface
             || memberType.SpecialType == SpecialType.System_Object
             || memberType.TypeDuplicateCounter != 0
             || memberType.IsTypeParameter)
            continue;

         _sb.Append(@"

      /// <summary>
      /// ").Append(_state.Settings.ConversionToValue == ConversionOperatorsGeneration.Implicit ? "Implicit" : "Explicit").Append(" conversion to type ").AppendMemberTypeForXmlComment(memberType).Append(@".
      /// </summary>
      /// <param name=""obj"">Object to convert.</param>
      /// <returns>Inner value of type ").AppendMemberTypeForXmlComment(memberType).Append(@".</returns>
      /// <exception cref=""System.InvalidOperationException"">If the inner value is not a ").AppendMemberTypeForXmlComment(memberType).Append(@".</exception>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public static ").AppendConversionOperator(_state.Settings.ConversionToValue).Append(" operator ").AppendTypeFullyQualified(memberType).Append("(").AppendTypeFullyQualified(_state).Append(@" obj)
      {
         return obj.As").Append(memberType.Name).Append(@";
      }");
      }
   }

   private void GenerateEqualityOperators()
   {
      _sb.Append(@"

      /// <summary>
      /// Compares two instances of ").AppendTypeForXmlComment(_state).Append(@".
      /// </summary>
      /// <param name=""obj"">Instance to compare.</param>
      /// <param name=""other"">Another instance to compare.</param>
      /// <returns><c>true</c> if objects are equal; otherwise <c>false</c>.</returns>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public static bool operator ==(").AppendTypeFullyQualifiedNullAnnotated(_state).Append(" obj, ").AppendTypeFullyQualifiedNullAnnotated(_state).Append(@" other)
      {");

      if (_state.IsReferenceType)
      {
         _sb.Append(@"
         if (global::System.Object.ReferenceEquals(obj, null))
            return global::System.Object.ReferenceEquals(other, null);
");
      }

      _sb.Append(@"
         return obj.Equals(other);
      }

      /// <summary>
      /// Compares two instances of ").AppendTypeForXmlComment(_state).Append(@".
      /// </summary>
      /// <param name=""obj"">Instance to compare.</param>
      /// <param name=""other"">Another instance to compare.</param>
      /// <returns><c>false</c> if objects are equal; otherwise <c>true</c>.</returns>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public static bool operator !=(").AppendTypeFullyQualifiedNullAnnotated(_state).Append(" obj, ").AppendTypeFullyQualifiedNullAnnotated(_state).Append(@" other)
      {
         return !(obj == other);
      }");
   }

   private void GenerateToString()
   {
      _sb.Append(@"

      /// <inheritdoc />
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public override string? ToString()
      {
         return this._valueIndex switch
         {");

      if (!_state.IsReferenceType && !_firstMemberIsDefault)
      {
         _sb.Append($@"
            0 => throw new global::System.InvalidOperationException($""This struct of type '{_state.Name}' is not initialized. Make sure all fields, properties and variables are initialized with non-default values.""),");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         _sb.Append(@"
            ").Append(MemberIndex(i)).Append(" => ");

         if (memberType.Setting.IsStateless)
         {
            _sb.Append("default(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberType).Append(")");
         }
         else
         {
            _sb.AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType);
         }

         if (memberType.SpecialType != SpecialType.System_String)
         {
            if (memberType.IsReferenceType || memberType is { IsTypeParameter: true, IsValueType: false })
               _sb.Append("?");

            _sb.Append(".ToString()");
         }

         _sb.Append(",");
      }

      _sb.Append(@"
            _ => throw new global::System.IndexOutOfRangeException($""Unexpected value index '{this._valueIndex}'."")
         };
      }");
   }

   private void GenerateGetHashCode()
   {
      _sb.Append(@"

      /// <inheritdoc />
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public override int GetHashCode()
      {
         return this._valueIndex switch
         {");

      if (!_state.IsReferenceType && !_firstMemberIsDefault)
      {
         _sb.Append($@"
            0 => throw new global::System.InvalidOperationException($""This struct of type '{_state.Name}' is not initialized. Make sure all fields, properties and variables are initialized with non-default values.""),");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         _sb.Append(@"
            ").Append(MemberIndex(i)).Append(" => ");

         if (memberType.Setting.IsStateless)
         {
            _sb.Append("typeof(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberType).Append(")");
         }
         else if (memberType.IsTypeParameter)
         {
            _sb.Append("global::System.Collections.Generic.EqualityComparer<").AppendTypeFullyQualified(memberType).Append(">.Default.GetHashCode(")
               .AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType, nullAnnotated: false, suppressed: true).Append("!)");

            _sb.Append(",");
            continue;
         }
         else
         {
            _sb.AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType);
         }

         if (memberType.IsReferenceType)
            _sb.Append("?");

         _sb.Append(".GetHashCode(");

         if (memberType.SpecialType == SpecialType.System_String)
            _sb.Append("global::System.StringComparison.").Append(_state.Settings.DefaultStringComparison);

         _sb.Append(")");

         if (memberType.IsReferenceType)
            _sb.Append(" ?? 0");

         _sb.Append(",");
      }

      _sb.Append(@"
            _ => throw new global::System.IndexOutOfRangeException($""Unexpected value index '{this._valueIndex}'."")
         };
      }");
   }

   private void GenerateEquals()
   {
      _sb.Append(@"

      /// <inheritdoc />
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public override bool Equals(object? other)
      {");

      if (_state.IsRefStruct)
      {
         _sb.Append(@"
         return false;");
      }
      else
      {
         _sb.Append(@"
         return other is ").AppendTypeFullyQualified(_state).Append(" obj && Equals(obj);");
      }

      _sb.Append(@"
      }

      /// <inheritdoc />
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public bool Equals(").AppendTypeFullyQualifiedNullAnnotated(_state).Append(@" other)
      {");

      if (_state.IsReferenceType)
      {
         _sb.Append(@"
         if (global::System.Object.ReferenceEquals(other, null))
            return false;

         if (ReferenceEquals(this, other))
            return true;
");
      }

      _sb.Append(@"
         if (this._valueIndex != other._valueIndex)
            return false;

         return this._valueIndex switch
         {");

      if (!_state.IsReferenceType && !_firstMemberIsDefault)
      {
         _sb.Append($@"
            0 => throw new global::System.InvalidOperationException($""This struct of type '{_state.Name}' is not initialized. Make sure all fields, properties and variables are initialized with non-default values.""),");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];
         var useSharedObjectBackingField = _state.UseSharedObjectBackingField(_useSharedObjectForRefTypes, memberType);

         _sb.Append(@"
            ").Append(MemberIndex(i)).Append(" => ");

         if (memberType.Setting.IsStateless)
         {
            _sb.Append("true");
         }
         else if (memberType.IsTypeParameter)
         {
            _sb.Append("global::System.Collections.Generic.EqualityComparer<").AppendTypeFullyQualified(memberType).Append(">.Default.Equals(")
               .AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType, nullAnnotated: false, suppressed: true).Append(", ")
               .AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType, nullAnnotated: false, suppressed: true, qualifier: "other").Append(")");
         }
         else
         {
            // The null short-circuit only makes sense when the backing field can actually be
            // null. When the typed single backing field is non-nullable (SingleBackingFieldType
            // set to a non-nullable value type, or a reference type with no nullable members),
            // the check is unreachable and would emit CS8073 in user code -- skip it.
            var sharedFieldIsNullable = _state.SharedBackingFieldIsNullable();
            var emitNullShortCircuit = memberType.IsReferenceType
                                       && (!useSharedObjectBackingField || sharedFieldIsNullable);

            if (emitNullShortCircuit)
            {
               _sb.Append("global::System.Object.ReferenceEquals(this.").AppendBackingFieldName(useSharedObjectBackingField, memberType).Append(", null) ? global::System.Object.ReferenceEquals(other.").AppendBackingFieldName(_state, _useSharedObjectForRefTypes, memberType).Append(", null) : ");
            }

            _sb.AppendBackingFieldAccess(useSharedObjectBackingField, memberType, nullAnnotated: false, suppressed: true, sharedFieldIsNullable: sharedFieldIsNullable).Append(".Equals(").AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType, qualifier: "other");

            if (memberType.SpecialType == SpecialType.System_String)
               _sb.Append(", global::System.StringComparison.").Append(_state.Settings.DefaultStringComparison);

            _sb.Append(")");
         }

         _sb.Append(",");
      }

      _sb.Append(@"
            _ => throw new global::System.IndexOutOfRangeException($""Unexpected value index '{this._valueIndex}'."")
         };
      }");
   }

   private void GenerateSwitchForAction(bool withState, bool isPartially)
   {
      _sb.Append(@"

#pragma warning disable CS0436 // InstantHandleAttribute may come from a different assembly
      /// <summary>
      /// Executes an action depending on the current value.
      /// </summary>");

      if (withState)
      {
         _sb.Append(@"
      /// <param name=""").Append(_switchMapStateArgumentName).Append(@""">State to be passed to the callbacks.</param>");
      }

      if (isPartially)
      {
         _sb.Append(@"
      /// <param name=""").Append(_switchMapDefaultArgumentName).Append(@""">The action to execute if no value-specific action is provided.</param>");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         _sb.Append(@"
      /// <param name=""").AppendArgumentName(memberType.ArgumentName).Append(@""">The action to execute if the current value is of type ").AppendMemberTypeForXmlComment(memberType).Append(".</param>");
      }

      if (!_state.IsReferenceType && !_firstMemberIsDefault)
      {
         _sb.Append(@"
      /// <exception cref=""System.InvalidOperationException"">If the union (struct) is not initialized or initialized with default value.</exception>");
      }

      _sb.Append(@"
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerStepThroughAttribute]
      public void ").Append(isPartially ? Constants.Methods.SWITCH_PARTIALLY : Constants.Methods.SWITCH);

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

         _sb.Append("object?>? @").Append(_switchMapDefaultArgumentName).Append(" = null,");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         if (i != 0)
            _sb.Append(",");

         _sb.Append(@"
         [global::JetBrains.Annotations.InstantHandleAttribute] global::System.Action<");

         if (withState)
            _sb.Append("TState, ");

         _sb.AppendTypeFullyQualified(memberType).Append(">");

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

      GenerateIndexBasedActionSwitchBody(withState, isPartially);

      _sb.Append(@"
      }
#pragma warning restore CS0436 // InstantHandleAttribute may come from a different assembly");
   }

   private void GenerateIndexBasedActionSwitchBody(bool withState, bool isPartially)
   {
      _sb.Append(@"
         switch (this._valueIndex)
         {");

      if (!_state.IsReferenceType && !_firstMemberIsDefault)
      {
         _sb.Append($@"
            case 0:
               throw new global::System.InvalidOperationException($""This struct of type '{_state.Name}' is not initialized. Make sure all fields, properties and variables are initialized with non-default values."");");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         _sb.Append(@"
            case ").Append(MemberIndex(i)).Append(":");

         if (isPartially)
         {
            _sb.Append(@"
               if (global::System.Object.ReferenceEquals(").AppendEscaped(memberType.ArgumentName).Append(@", null))
                  break;
");
         }

         _sb.Append(@"
               ").AppendEscaped(memberType.ArgumentName).Append("(");

         if (withState)
            _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");

         if (memberType.Setting.IsStateless)
         {
            _sb.Append("default(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberType).Append(")");
         }
         else
         {
            _sb.AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType).Append((memberType.IsReferenceType || memberType is { IsTypeParameter: true, IsValueType: false }) && memberType.NullableAnnotation != NullableAnnotation.Annotated ? "!" : null);
         }

         _sb.Append(@");
               return;");
      }

      _sb.Append(@"
            default:
               throw new global::System.IndexOutOfRangeException($""Unexpected value index '{this._valueIndex}'."");
         }");

      if (isPartially)
      {
         _sb.Append(@"

         @").Append(_switchMapDefaultArgumentName).Append("?.Invoke(");

         if (withState)
            _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");

         _sb.Append("this.").Append(_state.Settings.ValueMemberName).Append(");");
      }
   }

   private void GenerateSwitchForFunc(bool withState, bool isPartially)
   {
      _sb.Append(@"

#pragma warning disable CS0436 // InstantHandleAttribute may come from a different assembly
      /// <summary>
      /// Executes a function depending on the current value.
      /// </summary>");

      if (withState)
      {
         _sb.Append(@"
      /// <param name=""").Append(_switchMapStateArgumentName).Append(@""">State to be passed to the callbacks.</param>");
      }

      if (isPartially)
      {
         _sb.Append(@"
      /// <param name=""").Append(_switchMapDefaultArgumentName).Append(@""">The function to execute if no value-specific action is provided.</param>");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         _sb.Append(@"
      /// <param name=""").AppendArgumentName(memberType.ArgumentName).Append(@""">The function to execute if the current value is of type ").AppendMemberTypeForXmlComment(memberType).Append(".</param>");
      }

      if (!_state.IsReferenceType && !_firstMemberIsDefault)
      {
         _sb.Append(@"
      /// <exception cref=""System.InvalidOperationException"">If the union (struct) is not initialized or initialized with default value.</exception>");
      }

      _sb.Append(@"
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerStepThroughAttribute]
      public TResult ").Append(isPartially ? Constants.Methods.SWITCH_PARTIALLY : Constants.Methods.SWITCH);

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

         _sb.Append("object?, TResult> @").Append(_switchMapDefaultArgumentName).Append(",");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         if (i != 0)
            _sb.Append(",");

         _sb.Append(@"
         ");

         _sb.Append("[global::JetBrains.Annotations.InstantHandleAttribute] global::System.Func<");

         if (withState)
            _sb.Append("TState, ");

         _sb.AppendTypeFullyQualified(memberType).Append(", TResult>");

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

      GenerateIndexBasedFuncSwitchBody(withState, isPartially);

      _sb.Append(@"
      }
#pragma warning restore CS0436 // InstantHandleAttribute may come from a different assembly");
   }

   private void GenerateIndexBasedFuncSwitchBody(bool withState, bool isPartially)
   {
      _sb.Append(@"
         switch (this._valueIndex)
         {");

      if (!_state.IsReferenceType && !_firstMemberIsDefault)
      {
         _sb.Append($@"
            case 0:
               throw new global::System.InvalidOperationException($""This struct of type '{_state.Name}' is not initialized. Make sure all fields, properties and variables are initialized with non-default values."");");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         _sb.Append(@"
            case ").Append(MemberIndex(i)).Append(":");

         if (isPartially)
         {
            _sb.Append(@"
               if (global::System.Object.ReferenceEquals(").AppendEscaped(memberType.ArgumentName).Append(@", null))
                  break;
");
         }

         _sb.Append(@"
               return ").AppendEscaped(memberType.ArgumentName).Append("(");

         if (withState)
            _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");

         if (memberType.Setting.IsStateless)
         {
            _sb.Append("default(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberType).Append(")");
         }
         else
         {
            _sb.AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType).Append(memberType is { IsReferenceType: true, Setting.IsNullableReferenceType: false } or { IsTypeParameter: true, IsValueType: false } ? "!" : null);
         }

         _sb.Append(");");
      }

      _sb.Append(@"
            default:
               throw new global::System.IndexOutOfRangeException($""Unexpected value index '{this._valueIndex}'."");
         }");

      if (isPartially)
      {
         _sb.Append(@"

         return @").Append(_switchMapDefaultArgumentName).Append("(");

         if (withState)
            _sb.AppendEscaped(_switchMapStateArgumentName).Append(", ");

         _sb.Append("this.").Append(_state.Settings.ValueMemberName).Append(");");
      }
   }

   private void GenerateMap(bool isPartially)
   {
      _sb.Append(@"

      /// <summary>
      /// Maps current value to an instance of type <typeparamref name=""TResult""/>.
      /// </summary>");

      if (isPartially)
      {
         _sb.Append(@"
      /// <param name=""").Append(_switchMapDefaultArgumentName).Append(@""">The instance to return if no value is provided for the current value.</param>");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         _sb.Append(@"
      /// <param name=""").AppendArgumentName(memberType.ArgumentName).Append(@""">The instance to return if the current value is of type ").AppendMemberTypeForXmlComment(memberType).Append(".</param>");
      }

      if (!_state.IsReferenceType && !_firstMemberIsDefault)
      {
         _sb.Append(@"
      /// <exception cref=""System.InvalidOperationException"">If the union (struct) is not initialized or initialized with default value.</exception>");
      }

      _sb.Append(@"
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerStepThroughAttribute]
      public TResult ").Append(isPartially ? Constants.Methods.MAP_PARTIALLY : Constants.Methods.MAP).Append("<TResult>(");

      if (isPartially)
      {
         _sb.Append(@"
         TResult @").Append(_switchMapDefaultArgumentName).Append(",");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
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

         _sb.Append(" ").AppendEscaped(_state.MemberTypes[i].ArgumentName);

         if (isPartially)
            _sb.Append(" = default");
      }

      _sb.Append(@")
		   where TResult : allows ref struct
      {");

      GenerateIndexBasedMapSwitchBody(isPartially);

      _sb.Append(@"
      }");
   }

   private void GenerateIndexBasedMapSwitchBody(bool isPartially)
   {
      _sb.Append(@"
         switch (this._valueIndex)
         {");

      if (!_state.IsReferenceType && !_firstMemberIsDefault)
      {
         _sb.Append($@"
            case 0:
               throw new global::System.InvalidOperationException($""This struct of type '{_state.Name}' is not initialized. Make sure all fields, properties and variables are initialized with non-default values."");");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         _sb.Append(@"
            case ").Append(MemberIndex(i)).Append(":");

         if (isPartially)
         {
            _sb.Append(@"
               if (!").AppendEscaped(memberType.ArgumentName).Append(@".IsSet)
                  break;
");
         }

         _sb.Append(@"
               return ").AppendEscaped(memberType.ArgumentName);

         if (isPartially)
            _sb.Append(".Value");

         _sb.Append(";");
      }

      _sb.Append(@"
            default:
               throw new global::System.InvalidOperationException($""Unexpected value index '{this._valueIndex}'."");
         }");

      if (isPartially)
      {
         _sb.Append(@"

         return @").Append(_switchMapDefaultArgumentName).Append(";");
      }
   }

   private void GenerateConstructors()
   {
      var valueArgName = ArgumentName.Create("value", renderAsIs: true);

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         if (memberType.TypeDuplicateCounter > 1)
            continue;

         var needsIndexedConstructor = memberType.TypeDuplicateCounter != 0;
         var argName = needsIndexedConstructor ? valueArgName : memberType.ArgumentName;

         _sb.Append(@"
");

         if (!needsIndexedConstructor)
         {
            _sb.Append(@"
      /// <summary>
      /// Initializes new instance with <paramref name=""").AppendArgumentName(argName).Append(@"""/>.
      /// </summary>
      /// <param name=""").AppendArgumentName(argName).Append(@""">Value to create a new instance for.</param>");
         }

         _sb.Append(@"
      ").Append(GENERATED_CODE_ATTRIBUTE);

         if (needsIndexedConstructor)
         {
            _sb.Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]");
         }

         _sb.Append(@"
      ").AppendAccessModifier(needsIndexedConstructor ? UnionConstructorAccessModifier.Private : _state.Settings.ConstructorAccessModifier).Append(" ").Append(_state.Name).Append("(")
            ;

         if (needsIndexedConstructor)
         {
            _sb.AppendTypeFullyQualifiedNullAnnotated(memberType).Append(" ").Append("@value, int @valueIndex");
         }
         else
         {
            _sb.AppendTypeFullyQualified(memberType).Append(" ").AppendEscaped(memberType.ArgumentName);
         }

         _sb.Append(@")
      {");

         if (!needsIndexedConstructor && !memberType.Setting.IsStateless)
         {
            _sb.Append(@"
         ").Append(Constants.Methods.NORMALIZE).Append(memberType.Name).Append("(ref ").AppendEscaped(memberType.ArgumentName).Append(");");
         }

         GenerateConstructorBackingFieldAssignment(memberType, needsIndexedConstructor, argName);

         _sb.Append(@"
         this._valueIndex = ");

         if (needsIndexedConstructor)
         {
            _sb.Append("@valueIndex");
         }
         else
         {
            _sb.Append(MemberIndex(i));
         }

         _sb.Append(@";
      }");
      }
   }

   // Emits the backing field assignment inside a constructor. For a non-indexed (unique) member the
   // assignment is unconditional and identical to the historic output. For the shared indexed constructor
   // of a duplicated type the behavior depends on the members of that type group:
   //  - all-stateful group: assign the incoming value unconditionally (historic output),
   //  - all-stateless group: assign the cached boxed default when present, otherwise nothing (historic),
   //  - mixed group: branch on @valueIndex, because the single constructor serves both stateful and
   //    stateless indexes of the same type. Stateful indexes assign the incoming value, stateless indexes
   //    keep the all-stateless behavior for that index.
   private void GenerateConstructorBackingFieldAssignment(
      AdHocUnionMemberTypeState memberType,
      bool needsIndexedConstructor,
      ArgumentName argName)
   {
      if (!needsIndexedConstructor)
      {
         if (!memberType.Setting.IsStateless)
         {
            _sb.Append(@"
         ").AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType, false).Append(" = ").AppendEscaped(argName).Append(";");
         }
         else if (memberType.HasCachedBoxedDefault(_state))
         {
            // Stateless struct member stored in the shared single backing field: assign the cached boxed
            // default so the collapsed Value getter returns default(T) boxed instead of null.
            _sb.Append(@"
         this._obj = _cachedBoxed").Append(memberType.Name).Append(";");
         }

         return;
      }

      // Indexed constructor: collect all members of this type group with their discriminator indexes, in
      // declaration order. Members are grouped by the shared backing field name, the same grouping the
      // duplicate counter uses (see DeclaresTypedStorage), so that nullable and non-nullable annotations
      // of one underlying type stay in the same group.
      var group = new List<(int Index, AdHocUnionMemberTypeState Member)>();

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var candidate = _state.MemberTypes[i];

         if (candidate.BackingFieldName.Name == memberType.BackingFieldName.Name)
            group.Add((MemberIndex(i), candidate));
      }

      var hasStateful = group.Any(g => !g.Member.Setting.IsStateless);
      var hasStateless = group.Any(g => g.Member.Setting.IsStateless);

      // All duplicates of a type share the same backing field name and field access, so the stateful
      // representative and the counter==1 member produce identical field access. Pick a stateful member
      // for clarity; for an all-stateless group the field access is unused.
      var statefulRepresentative = group.FirstOrDefault(g => !g.Member.Setting.IsStateless).Member ?? memberType;

      // The cached boxed default field is declared once for the whole type group by the member that
      // satisfies DeclaresCachedBoxedDefaultField. Any stateless index of the group reads that one field,
      // so its name has to come from the declaring member, not from the possibly-later stateless member.
      var cachedBoxedFieldOwner = group.FirstOrDefault(g => g.Member.DeclaresCachedBoxedDefaultField(_state)).Member;

      // The parameter of the indexed constructor is null-annotated, a typed single backing field of a reference type is not.
      var suppressNullOfValue = _state.HasNonNullableTypedSharedField()
                                && (statefulRepresentative.IsReferenceType || statefulRepresentative is { IsTypeParameter: true, IsValueType: false });

      if (!hasStateless)
      {
         // All-stateful group: unconditional assignment, identical to the historic output.
         _sb.Append(@"
         ").AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, statefulRepresentative, false).Append(" = @value").Append(suppressNullOfValue ? "!" : null).Append(";");
         return;
      }

      if (!hasStateful)
      {
         // All-stateless group: assign the cached boxed default when present, otherwise nothing.
         if (!ReferenceEquals(cachedBoxedFieldOwner, null))
         {
            _sb.Append(@"
         this._obj = _cachedBoxed").Append(cachedBoxedFieldOwner.Name).Append(";");
         }

         return;
      }

      // Mixed group: the single indexed constructor serves both stateful and stateless indexes, so the
      // assignment has to depend on @valueIndex.
      _sb.Append(@"
         switch (@valueIndex)
         {");

      foreach (var (index, member) in group)
      {
         _sb.Append(@"
            case ").Append(index).Append(":");

         if (!member.Setting.IsStateless)
         {
            _sb.Append(@"
               ").AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, statefulRepresentative, false).Append(" = @value;");
         }
         else if (!ReferenceEquals(cachedBoxedFieldOwner, null))
         {
            _sb.Append(@"
               this._obj = _cachedBoxed").Append(cachedBoxedFieldOwner.Name).Append(";");
         }

         _sb.Append(@"
               break;");
      }

      _sb.Append(@"
         }");
   }

   private void GenerateMemberTypeFieldsAndProps()
   {
      var singleBackingFieldType = _state.Settings.SingleBackingFieldType?.FullyQualified;
      var singleBackingFieldIsNullable = _state.SingleBackingFieldNeedsNullableAnnotation();
      // With UseSingleBackingField a stateless struct member is stored boxed in the shared field.
      // The legacy path (no SingleBackingFieldType) boxes into `object`; the typed path into the base type.
      var boxedFieldType = singleBackingFieldType ?? "object";

      // Pass 1: emit `private static readonly` cached boxed defaults for stateless struct members.
      // Static fields are emitted before any instance fields per project convention.
      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         if (!memberType.DeclaresCachedBoxedDefaultField(_state))
            continue;

         _sb.Append(@"
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      private static readonly ").Append(boxedFieldType).Append(memberType.IsNullableStruct && _state.Settings.SingleBackingFieldType is not { IsNullableStruct: true } ? "?" : null).Append(" _cachedBoxed").Append(memberType.Name).Append(" = default(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberType).Append(");");
      }

      // Pass 2: emit the shared non-static `_obj` field. The condition lives in
      // HasSharedObjectBackingField so that the field emission and the Value getter, which reads
      // the field, cannot drift apart.
      if (_state.HasSharedObjectBackingField(_useSharedObjectForRefTypes))
      {
         if (!ReferenceEquals(singleBackingFieldType, null))
         {
            // A stateless member without a cached boxed default assigns nothing, so a non-nullable field gets the initializer `null!`.
            _sb.Append(@"
      private readonly ").Append(singleBackingFieldType).Append(singleBackingFieldIsNullable ? "?" : null).Append(" _obj").Append(_state.HasNonNullableTypedSharedField() && _state.MemberTypes.Any(m => m.Setting.IsStateless && (!m.HasCachedBoxedDefault(_state) || m.TypeDuplicateCounter != 0)) ? " = null!" : null).Append(";");
         }
         else
         {
            _sb.Append(@"
      private readonly object? _obj;");
         }
      }

      // Pass 3: emit per-member non-shared instance fields.
      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         // Exactly one member per type group declares the shared backing field. When the first
         // duplicate is stateless but a later one is stateful, the stateful member is the one that
         // declares it; all duplicates share the same field name, so the position does not matter.
         if (!memberType.DeclaresTypedStorage(_state))
            continue;

         if (_state.UseSharedObjectBackingField(_useSharedObjectForRefTypes, memberType))
            continue;

         _sb.Append(@"
      private readonly ").AppendTypeFullyQualifiedNullAnnotated(memberType).Append(" ").AppendBackingFieldName(memberType.BackingFieldName).Append(";");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];
         _sb.Append(@"

      /// <summary>
      /// Indication whether the current value is of type ").AppendMemberTypeForXmlComment(memberType).Append(@".
      /// </summary>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      public bool Is").Append(memberType.Name).Append(" => this._valueIndex == ").Append(MemberIndex(i)).Append(";");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];
         _sb.Append(@"

      /// <summary>
      /// Gets the current value as ").AppendMemberTypeForXmlComment(memberType).Append(@".
      /// </summary>
      /// <exception cref=""global::System.InvalidOperationException"">If the current value is not of type ").AppendMemberTypeForXmlComment(memberType).Append(@".</exception>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      public ").AppendTypeFullyQualified(memberType).Append(" As").Append(memberType.Name).Append(" => Is").Append(memberType.Name)
            .Append(" ? ");

         if (memberType.Setting.IsStateless)
         {
            _sb.Append("default(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberType).Append(")");
         }
         else
         {
            _sb.AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType).Append((memberType.IsReferenceType || memberType is { IsTypeParameter: true, IsValueType: false }) && memberType.NullableAnnotation != NullableAnnotation.Annotated ? "!" : null);
         }

         _sb.Append(" : throw new global::System.InvalidOperationException($\"'{nameof(");
         AppendUnionTypeNameForNameof();
         _sb.Append(")}' is not of type '").AppendTypeMinimallyQualified(memberType).Append("' but of type '{GetMemberTypeName()}'.\");");
      }
   }

   /// <summary>
   /// "nameof(global::TestUnion)" does not compile (CS8083): an alias-qualified name is an expression only
   /// when something follows the alias. A top-level type in the global namespace has nothing that could
   /// follow it, so the alias has to be dropped. Every other type keeps the fully qualified name.
   /// </summary>
   private void AppendUnionTypeNameForNameof()
   {
      if (ReferenceEquals(_state.Namespace, null) && _state.ContainingTypes.IsEmpty)
      {
         _sb.AppendTypeMinimallyQualified(_state);
      }
      else
      {
         _sb.AppendTypeFullyQualified(_state);
      }
   }

   private void GenerateGetMemberTypeName()
   {
      _sb.Append(@"

      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      private string GetMemberTypeName()
      {
         return this._valueIndex switch
         {");

      if (!_firstMemberIsDefault)
      {
         _sb.Append(@"
            0 => ""<uninitialized>"",");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         _sb.Append(@"
            ").Append(MemberIndex(i)).Append(@" => """).AppendTypeMinimallyQualified(memberType).Append(@""",");
      }

      _sb.Append(@"
            _ => throw new global::System.IndexOutOfRangeException($""Unexpected value index '{this._valueIndex}'."")
         };
      }");
   }

   private void GenerateRawValueGetter()
   {
      var hasNullableTypes = _state.HasNullableMemberTypes();
      var singleBackingFieldType = _state.Settings.SingleBackingFieldType?.FullyQualified;
      var singleBackingFieldNeedsNullable = _state.SingleBackingFieldNeedsNullableAnnotation();

      _sb.Append(@"

      /// <summary>
      /// Gets the current value as ");

      if (!ReferenceEquals(singleBackingFieldType, null))
      {
         // Match the codebase XML-doc convention (see AppendTypeForXmlComment in
         // StringBuilderExtensions): generic / array / nullable / tuple type names contain
         // characters that are invalid inside a "cref" attribute -- use <c>...&lt;T&gt;</c>.
         var hasProblematicCharsForXmlDocs = singleBackingFieldType.IndexOfAny(['<', '[', '?', '(']) > -1;

         if (hasProblematicCharsForXmlDocs)
         {
            _sb.Append("<c>").Append(singleBackingFieldType.Replace("<", "&lt;").Replace(">", "&gt;")).Append("</c>.");
         }
         else
         {
            _sb.Append("<see cref=\"").Append(singleBackingFieldType).Append("\"/>.");
         }
      }
      else
      {
         _sb.Append(@"<see cref=""object""/>.");
      }

      _sb.Append(@"
      /// </summary>");

      if (!_state.IsReferenceType && !_firstMemberIsDefault)
      {
         _sb.Append(@"
      /// <exception cref=""System.InvalidOperationException"">If the union (struct) is not initialized or initialized with default value.</exception>");
      }

      _sb.Append(@"
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      ").RenderAccessModifier(_state.Settings.ValueMemberAccessModifier).Append(" ");

      if (!ReferenceEquals(singleBackingFieldType, null))
      {
         // Value-type backing fields are honored as written: typeof(int) -> int, typeof(int?) -> int?.
         // Only reference-type backing fields gain an extra "?" when any member contributes nullability.
         _sb.Append(singleBackingFieldType).Append(singleBackingFieldNeedsNullable ? "?" : null);
      }
      else
      {
         _sb.Append("object").Append(hasNullableTypes ? "?" : null);
      }

      _sb.Append(" ").Append(_state.Settings.ValueMemberName).Append(" => ");

      // The short-circuit is only valid when the shared field exists and every member really reads
      // it. A union whose members are all stateless has no shared field at all, and a stateless
      // struct member without a typed single backing field never gets a value assigned.
      // The auto-sharing path reaches this point as well: with 2 or more distinct non-stateless
      // reference type members the generator merges them into `_obj` without any opt-in setting,
      // and then every arm of the discriminator switch is the same expression.
      var collapseToSharedField = _state.HasSharedObjectBackingField(_useSharedObjectForRefTypes)
                                  && _state.AllMembersReadSharedObjectField(_useSharedObjectForRefTypes);

      // The legacy UseSingleBackingField path emits "!" unconditionally to keep its snapshots
      // byte-for-byte stable. The auto-sharing path follows the rule of the switch arms it
      // replaces: suppress only when Value is declared non-nullable.
      var emitSuppression = ReferenceEquals(singleBackingFieldType, null)
                            && (_state.Settings.UseSingleBackingField || !hasNullableTypes);

      // MapToFirstMember struct union whose T1 is a stateless struct stored as a cached boxed default:
      // `default(TUnion)` runs no constructor, so `_obj` is null there while a constructed T1 carries the
      // boxed default. Reading `_obj` directly would break the single-representation invariant. `_obj ??
      // _cachedBoxedT1` is not safe in general, because another member (a stateless reference type, or a
      // nullable member) may legitimately store null. Emit the discriminator switch instead, with arm 0
      // returning the cached boxed default (no allocation).
      if (collapseToSharedField && _firstMemberIsDefault && _state.MemberTypes[0].HasCachedBoxedDefault(_state))
      {
         _sb.Append(@"this._valueIndex switch
      {
         0 => _cachedBoxed").Append(_state.MemberTypes[0].Name).Append(@",
         _ => this._obj").Append(emitSuppression ? "!" : null).Append(@"
      };");
         return;
      }

      // Class unions, and struct unions that map `default` to the first member, cannot be in an
      // uninitialized state that must throw, so the getter reads the shared field directly.
      if (collapseToSharedField && (_state.IsReferenceType || _firstMemberIsDefault))
      {
         _sb.Append("this._obj").Append(emitSuppression ? "!" : null).Append(";");
         return;
      }

      // Struct unions: every arm of a full discriminator switch would collapse to the same
      // `this._obj`. Emit a single index check + return instead. A `default(StructUnion).Value`
      // must throw to match the contract documented above and emitted by IsTx/AsTx/Switch/Map.
      if (collapseToSharedField)
      {
         _sb.Append($@"this._valueIndex == 0
         ? throw new global::System.InvalidOperationException($""This struct of type '{_state.Name}' is not initialized. Make sure all fields, properties and variables are initialized with non-default values."")
         : this._obj").Append(emitSuppression ? "!" : null).Append(";");
         return;
      }

      _sb.Append(@"this._valueIndex switch
      {");

      if (!_state.IsReferenceType && !_firstMemberIsDefault)
      {
         _sb.Append($@"
         0 => throw new global::System.InvalidOperationException($""This struct of type '{_state.Name}' is not initialized. Make sure all fields, properties and variables are initialized with non-default values.""),");
      }

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         _sb.Append(@"
         ").Append(MemberIndex(i)).Append(" => ");

         // Without the cast the switch expression takes the best common type of its arms. When one member type converts
         // implicitly to another (int to double, or a user-defined conversion), every arm is converted to that type.
         // With a typed single backing field the arms have that type or convert to it only, so no cast is needed.
         if (ReferenceEquals(singleBackingFieldType, null))
            _sb.Append("(object").Append(hasNullableTypes ? "?" : null).Append(")");

         if (memberType.Setting.IsStateless)
         {
            // A type parameter carries no constraint that makes `default(T)` convertible to a typed
            // single backing field, so the value is routed through `object` to keep the generated
            // code compiling for every type argument. A non-nullable field gets the suppression on `default(T)`
            // so that the cast never produces a nullability warning.
            if (!ReferenceEquals(singleBackingFieldType, null) && memberType.IsTypeParameter)
            {
               _sb.Append("(").Append(singleBackingFieldType).Append(singleBackingFieldNeedsNullable ? "?" : null)
                  .Append(")(object?)default(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberType).Append(")").Append(singleBackingFieldNeedsNullable ? null : "!");
            }
            else
            {
               _sb.Append("default(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberType).Append(")");
            }
         }
         else
         {
            _sb.AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType, withCast: false, nullAnnotated: false, suppressed: false).Append((memberType.IsReferenceType || memberType is { IsTypeParameter: true, IsValueType: false } || (ReferenceEquals(singleBackingFieldType, null) && _state.UseSharedObjectBackingField(_useSharedObjectForRefTypes, memberType))) && !hasNullableTypes ? "!" : null);
         }

         _sb.Append(",");
      }

      _sb.Append(@"
         _ => throw new global::System.IndexOutOfRangeException($""Unexpected value index '{this._valueIndex}'."")
      };");
   }

   /// <summary>
   /// Generates the non-boxing access pattern of a C# 15 union: the property 'HasValue' and the methods 'TryGetValue'.
   /// When a union type has these members, a pattern on the union calls them and does not read the value property,
   /// so that a value type member is not boxed. Both members must give the same result as a test of the value property:
   /// 'HasValue' is true when the value is not null, and 'TryGetValue' is true when the value is not null and has the type.
   /// The members describe the value and not the member: 'TryGetValue' is false for a member that holds null.
   /// </summary>
   private void GenerateNonBoxingAccessMembers()
   {
      if (_state.GenerateHasValue)
         GenerateHasValue();

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         if (_state.MemberTypes[i].GenerateTryGetValue)
            GenerateTryGetValue(_state.MemberTypes[i], i);
      }
   }

   private void GenerateHasValue()
   {
      _sb.Append(@"

      /// <summary>
      /// Indication whether the union holds a value that is not <c>null</c>.
      /// The property is <c>false</c> when the current member holds <c>null</c>").Append(!_state.IsReferenceType && !_firstMemberIsDefault ? ", and for the default value of the struct" : null).Append(@".
      /// The C# compiler reads this property for patterns on the union.
      /// </summary>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
      public bool ").Append(Constants.Members.HAS_VALUE).Append(@" => this._valueIndex switch
      {");

      for (var i = 0; i < _state.MemberTypes.Length; i++)
      {
         var memberType = _state.MemberTypes[i];

         _sb.Append(@"
         ").Append(MemberIndex(i)).Append(" => ");

         if (memberType is { IsValueType: true, IsNullableStruct: false })
         {
            _sb.Append("true");
         }
         else if (memberType.Setting.IsStateless)
         {
            // The value of a stateless member is 'default(T)'.
            if (memberType.IsReferenceType || memberType.IsNullableStruct)
            {
               _sb.Append("false");
            }
            else
            {
               _sb.Append("!global::System.Object.ReferenceEquals(default(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberType).Append("), null)");
            }
         }
         else if (memberType.IsNullableStruct)
         {
            _sb.AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType).Append(".HasValue");
         }
         else
         {
            // ReferenceEquals keeps the reference comparison when the member type is a C# 15 union itself.
            // The same text serves a type parameter member: ReferenceEquals boxes such a value, and the boxed value is null only when the value is null.
            _sb.Append("!global::System.Object.ReferenceEquals(").AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType, withCast: false).Append(", null)");
         }

         _sb.Append(",");
      }

      _sb.Append(@"
         _ => false
      };");
   }

   private void GenerateTryGetValue(AdHocUnionMemberTypeState memberType, int memberIndex)
   {
      // A value type that is not 'Nullable<T>' is never null.
      var notNullText = memberType is { IsValueType: true, IsNullableStruct: false } ? null : " that is not <c>null</c>";

      _sb.Append(@"

      /// <summary>
      /// Gets the value of the union if the union holds a value of type ").AppendMemberTypeForXmlComment(memberType).Append(notNullText).Append(@".
      /// The C# compiler calls this method for a pattern of this type.
      /// </summary>
      /// <param name=""value"">The value if the method returns <c>true</c>; otherwise the default value.</param>
      /// <returns><c>true</c> if the union holds a value of type ").AppendMemberTypeForXmlComment(memberType).Append(notNullText).Append(@"; otherwise <c>false</c>.</returns>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
      public bool ").Append(Constants.Methods.TRY_GET_VALUE).Append("(");

      if (memberType.IsReferenceType)
         _sb.Append("[global::System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] ");

      _sb.Append("out ").AppendTypeFullyQualifiedWithoutNullAnnotation(memberType);

      // The parameter of a 'Nullable<T>' member has the type 'T' ("int?" becomes "int"), because the method never returns null
      // and the pattern type is 'T'.
      if (memberType.IsNullableStruct)
         _sb.Length -= 1;

      _sb.Append(@" value)
      {
         if (this._valueIndex == ").Append(MemberIndex(memberIndex)).Append(@")
         {
            value = ");

      // The read is inside the index check, because the read of a shared backing field is a cast that fails for another member.
      if (memberType.Setting.IsStateless)
      {
         _sb.Append("default(").AppendTypeFullyQualifiedWithoutNullAnnotation(memberType).Append(")");
      }
      else
      {
         _sb.AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType);

         if (memberType.IsNullableStruct)
            _sb.Append(".GetValueOrDefault()");
      }

      _sb.Append(@";
            return ");

      if (memberType.IsNullableStruct)
      {
         _sb.AppendBackingFieldAccess(_state, _useSharedObjectForRefTypes, memberType).Append(".HasValue");
      }
      else if (memberType.IsValueType)
      {
         _sb.Append("true");
      }
      else
      {
         // ReferenceEquals keeps the reference comparison when the member type is a C# 15 union itself.
         _sb.Append("!global::System.Object.ReferenceEquals(value, null)");
      }

      _sb.Append(@";
         }

         value = default;
         return false;
      }");
   }

   // Maps the zero-based member position to the discriminator value. With 'MapToFirstMember' the discriminator
   // is 0-based (T1 == 0), otherwise it is 1-based with 0 reserved for the uninitialized state.
   private int MemberIndex(int i) => _firstMemberIsDefault ? i : i + 1;
}

file static class Extensions
{
   public static StringBuilder AppendMemberTypes(this StringBuilder sb, ImmutableArray<AdHocUnionMemberTypeState> memberTypes)
   {
      for (var i = 0; i < memberTypes.Length; i++)
      {
         var member = memberTypes[i];

         if (i > 0)
            sb.Append(",");

         sb.Append(@"
                           typeof(").AppendTypeFullyQualifiedWithoutNullAnnotation(member).Append(")");
      }

      return sb;
   }

   public static bool HasNonNullableTypedSharedField(this AdHocUnionSourceGenState state)
   {
      return state.Settings.SingleBackingFieldType is { IsReferenceType: true }
             && !state.SingleBackingFieldNeedsNullableAnnotation();
   }

   public static bool HasNullableMemberTypes(this AdHocUnionSourceGenState state)
   {
      return state.MemberTypes.Any(t => t.IsNullableStruct || t.NullableAnnotation == NullableAnnotation.Annotated);
   }

   /// <summary>
   /// Whether the union declares the shared <c>_obj</c> field. The field is declared when at least one
   /// non-duplicate, non-stateless member uses it, or when a stateless struct member stores its cached
   /// boxed default in the field. The latter forces the declaration even for a union whose members are
   /// all stateless. A union whose members are all stateless reference types stores nothing, so it
   /// declares no field at all.
   /// <c>GenerateMemberTypeFieldsAndProps</c> emits the field from this predicate, and the collapsed
   /// raw value getter reads the field only when this predicate holds. Other generated members decide
   /// per member through <see cref="UseSharedObjectBackingField"/>, which is a separate condition.
   /// </summary>
   public static bool HasSharedObjectBackingField(
      this AdHocUnionSourceGenState state,
      bool useSharedObjectForRefTypes)
   {
      if (state.MemberTypes.Any(m => m.HasCachedBoxedDefault(state)))
         return true;

      return state.MemberTypes.Any(m => m.DeclaresTypedStorage(state)
                                        && state.UseSharedObjectBackingField(useSharedObjectForRefTypes, m));
   }

   /// <summary>
   /// Whether every member's raw value reads the shared <c>_obj</c> field, so that the discriminator
   /// switch of the raw value getter would collapse into arms that are all identical.
   /// </summary>
   public static bool AllMembersReadSharedObjectField(
      this AdHocUnionSourceGenState state,
      bool useSharedObjectForRefTypes)
   {
      return state.MemberTypes.All(m => m.Setting.IsStateless
                                           ? StatelessMemberReadsSharedObjectField(state, m)
                                           : state.UseSharedObjectBackingField(useSharedObjectForRefTypes, m));
   }

   /// <summary>
   /// A stateless member has no assignment of its own, so it only reads the same value from the
   /// shared field that the <c>default(T)</c> switch arm would return when:
   ///  - it is a reference type, because the field stays null and <c>default(T)</c> is null as well, or
   ///  - it is a struct and a single backing field is used, because then the constructor assigns
   ///    the cached boxed default. This also holds for a duplicated struct member, because the shared
   ///    indexed constructor assigns the cached boxed default for every stateless index of that type.
   /// A stateless type parameter gets no assignment at all, not even the cached boxed default, so it
   /// qualifies only when the type parameter is known to be a reference type. For a struct or an
   /// unconstrained type parameter the field stays null while <c>default(T)</c> is a boxed zero value.
   /// </summary>
   private static bool StatelessMemberReadsSharedObjectField(
      AdHocUnionSourceGenState state,
      AdHocUnionMemberTypeState memberType)
   {
      if (memberType.IsTypeParameter)
         return memberType.IsReferenceType;

      if (memberType.IsReferenceType)
         return true;

      return memberType.HasCachedBoxedDefault(state);
   }

   /// <summary>
   /// Whether the member's value is stored as a cached boxed default in the shared <c>_obj</c> field.
   /// Only a stateless struct member needs it, because a stateless reference type leaves the field null,
   /// which is its <c>default(T)</c> anyway. A type parameter is excluded because its <c>default(T)</c>
   /// is not known at generation time.
   /// This is the semantic predicate: a duplicated member is stored the same way as the first member of
   /// its type, because they share the single indexed constructor, which assigns the cached boxed default
   /// for every stateless index. Use <see cref="DeclaresCachedBoxedDefaultField"/> for the declaration site.
   /// </summary>
   public static bool HasCachedBoxedDefault(this AdHocUnionMemberTypeState memberType, AdHocUnionSourceGenState state)
   {
      return state.Settings.UseSingleBackingField
             && memberType.Setting.IsStateless
             && memberType.IsValueType
             && !memberType.IsTypeParameter;
   }

   /// <summary>
   /// Whether a <c>private static readonly</c> cached boxed default field is emitted for the member.
   /// The declaring member is the first member of its type group (grouped by the shared backing field
   /// name, like <see cref="DeclaresTypedStorage"/>) whose <see cref="HasCachedBoxedDefault"/> holds.
   /// The shared indexed constructor assigns that one field for every stateless index of the group.
   /// A stateful-first mixed group therefore declares the field at the later stateless member, not at
   /// the earlier stateful one, so the <c>TypeDuplicateCounter &lt;= 1</c> condition no longer applies.
   /// </summary>
   public static bool DeclaresCachedBoxedDefaultField(this AdHocUnionMemberTypeState memberType, AdHocUnionSourceGenState state)
   {
      if (!memberType.HasCachedBoxedDefault(state))
         return false;

      for (var i = 0; i < state.MemberTypes.Length; i++)
      {
         var other = state.MemberTypes[i];

         if (ReferenceEquals(other, memberType))
            return true;

         if (other.BackingFieldName.Name == memberType.BackingFieldName.Name && other.HasCachedBoxedDefault(state))
            return false;
      }

      return true;
   }

   /// <summary>
   /// Whether the member is the representative that declares and owns the typed backing field for its
   /// type group. Duplicate members of the same type share one backing field name, so exactly one member
   /// per type group must declare that field. The representative is the first non-stateless member of the
   /// group. The field is not declared by a stateless member, because a stateless member stores nothing.
   /// The earlier <c>TypeDuplicateCounter &lt;= 1</c> filter assumed the first duplicate declares storage,
   /// which breaks when the first duplicate is stateless while a later one is stateful. For a unique member
   /// (counter 0) this predicate reduces to <c>!IsStateless</c>. At most one member per type group
   /// satisfies it, or none when the whole group is stateless.
   /// Members are grouped by the emitted backing field name (<see cref="BackingFieldName"/>.Name), which is
   /// the same grouping the duplicate counter uses. Grouping by the fully qualified type name would split a
   /// group that mixes nullable and non-nullable annotations of the same underlying type (for example
   /// <c>string</c> and <c>string?</c>), which the duplicate counter treats as one group.
   /// </summary>
   public static bool DeclaresTypedStorage(this AdHocUnionMemberTypeState memberType, AdHocUnionSourceGenState state)
   {
      if (memberType.Setting.IsStateless)
         return false;

      for (var i = 0; i < state.MemberTypes.Length; i++)
      {
         var other = state.MemberTypes[i];

         if (ReferenceEquals(other, memberType))
            return true;

         if (other.BackingFieldName.Name == memberType.BackingFieldName.Name && !other.Setting.IsStateless)
            return false;
      }

      return true;
   }

   /// <summary>
   /// Whether the typed single backing field declaration needs an additional <c>?</c> annotation.
   /// Only reference-type backing fields gain a <c>?</c>; value-type backing fields are written
   /// exactly as the user specified them (so <c>typeof(int)</c> stays <c>int</c> and
   /// <c>typeof(int?)</c> stays <c>int?</c>) -- upgrading them based on member nullability would
   /// silently change the user's chosen type.
   /// </summary>
   public static bool SingleBackingFieldNeedsNullableAnnotation(this AdHocUnionSourceGenState state)
   {
      return state.Settings.SingleBackingFieldType is { IsReferenceType: true }
             && state.HasNullableMemberTypes();
   }

   /// <summary>
   /// Whether the shared backing field can hold a null value at runtime. Drives the null
   /// short-circuit in Equals and the "!" null-suppression operators.
   /// True when:
   ///  - the legacy <c>object?</c> path is used (SingleBackingFieldType not set), OR
   ///  - SingleBackingFieldType is itself a <c>Nullable&lt;T&gt;</c> struct (HasValue can be false), OR
   ///  - SingleBackingFieldType is a reference type and any member contributes nullability.
   /// </summary>
   public static bool SharedBackingFieldIsNullable(this AdHocUnionSourceGenState state)
   {
      return state.Settings.SingleBackingFieldType is null
             || state.Settings.SingleBackingFieldType is { IsNullableStruct: true }
             || (state.Settings.SingleBackingFieldType is { IsReferenceType: true } && state.HasNullableMemberTypes());
   }

   public static bool UseSharedObjectBackingField(
      this AdHocUnionSourceGenState state,
      bool useSharedObjectForRefTypes,
      AdHocUnionMemberTypeState memberType)
   {
      if (memberType.IsTypeParameter)
         return state.Settings.UseSingleBackingField;

      return state.Settings.UseSingleBackingField || (useSharedObjectForRefTypes && memberType.IsReferenceType);
   }

   public static StringBuilder AppendBackingFieldAccess(
      this StringBuilder sb,
      AdHocUnionSourceGenState state,
      bool useSharedObjectForRefTypes,
      AdHocUnionMemberTypeState memberType,
      bool withCast = true,
      bool nullAnnotated = true,
      bool suppressed = false,
      string qualifier = "this")
   {
      var useSharedObjectBackingField = state.UseSharedObjectBackingField(useSharedObjectForRefTypes, memberType);
      // When the single backing field is typed (SingleBackingFieldType set) and not annotated nullable,
      // the "!" null-suppression is redundant and we should not emit it.
      var sharedFieldIsNullable = state.SharedBackingFieldIsNullable();

      return AppendBackingFieldAccess(sb, useSharedObjectBackingField, memberType, withCast, nullAnnotated, suppressed, qualifier, sharedFieldIsNullable);
   }

   public static StringBuilder AppendBackingFieldAccess(
      this StringBuilder sb,
      bool useSharedObjectBackingField,
      AdHocUnionMemberTypeState memberType,
      bool withCast = true,
      bool nullAnnotated = true,
      bool suppressed = false,
      string qualifier = "this",
      bool sharedFieldIsNullable = true)
   {
      if (useSharedObjectBackingField)
      {
         if (withCast)
         {
            sb.Append("((");

            if (nullAnnotated)
            {
               sb.AppendTypeFullyQualifiedNullAnnotated(memberType);
            }
            else
            {
               sb.AppendTypeFullyQualified(memberType);
            }

            sb.Append(")");
         }

         sb.Append(qualifier).Append("._obj");

         if (withCast)
         {
            if (sharedFieldIsNullable
                && (suppressed || memberType is { IsReferenceType: false, IsNullableStruct: false }))
               sb.Append("!");

            sb.Append(")");
         }
      }
      else
      {
         sb.Append(qualifier).Append(".").AppendBackingFieldName(memberType.BackingFieldName);
      }

      return sb;
   }

   public static StringBuilder AppendBackingFieldName(
      this StringBuilder sb,
      AdHocUnionSourceGenState state,
      bool useSharedObjectForRefTypes,
      AdHocUnionMemberTypeState memberType)
   {
      var useSharedObjectBackingField = state.UseSharedObjectBackingField(useSharedObjectForRefTypes, memberType);

      return AppendBackingFieldName(sb, useSharedObjectBackingField, memberType);
   }

   public static StringBuilder AppendBackingFieldName(
      this StringBuilder sb,
      bool useSharedObjectBackingField,
      AdHocUnionMemberTypeState memberType)
   {
      return useSharedObjectBackingField
                ? sb.Append("_obj")
                : sb.AppendBackingFieldName(memberType.BackingFieldName);
   }
}
