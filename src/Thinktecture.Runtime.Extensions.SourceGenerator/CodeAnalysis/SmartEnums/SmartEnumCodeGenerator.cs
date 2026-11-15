using System.Globalization;
using System.Text;

namespace Thinktecture.CodeAnalysis.SmartEnums;

public sealed class SmartEnumCodeGenerator : SmartEnumAndValueObjectCodeGeneratorBase
{
   private readonly SmartEnumSourceGeneratorState _state;
   private readonly StringBuilder _sb;

   // The fixed Switch/Map parameters ('default' for partial overloads and the state parameter for with-state
   // overloads) must not collide with a per-item parameter whose name renders to the same identifier (e.g. an
   // item named "Default" or "State"), which would otherwise produce CS0100 in the generated signature.
   private readonly string _switchMapStateArgumentName;
   private readonly string _switchMapDefaultArgumentName;

   // The generated span-based lookup uses the alternate lookup of FrozenDictionary, which exists only when the
   // key equality comparer implements IAlternateEqualityComparer<ReadOnlySpan<char>, string>. Every accessor of
   // the library's own ComparerAccessors returns a BCL comparer that does, and so does the comparer used when no
   // accessor is configured. The decision below is therefore not a capability check on the comparer type: it only
   // tests whether the configured accessor lives in the namespace of ComparerAccessors. A user-written accessor
   // outside that namespace may return a comparer without that capability, so only then the generated code needs
   // the nullable field and the string-allocating fallback.
   private readonly bool _keyComparerIsKnownToSupportAlternateLookup;

   public override string CodeGeneratorName => "SmartEnum-CodeGenerator";
   public override string FileNameSuffix => ".SmartEnum";

   public SmartEnumCodeGenerator(SmartEnumSourceGeneratorState state, StringBuilder stringBuilder)
   {
      _state = state ?? throw new ArgumentNullException(nameof(state));
      _sb = stringBuilder ?? throw new ArgumentNullException(nameof(stringBuilder));

      var itemArgumentNames = new HashSet<string>(StringComparer.Ordinal);

      for (var i = 0; i < _state.Items.Count; i++)
      {
         itemArgumentNames.Add(StringBuilderExtensions.RenderArgumentName(_state.Items[i].ArgumentName));
      }

      _switchMapStateArgumentName = StringBuilderExtensions.MakeNonCollidingParameterName(_state.Settings.SwitchMapStateParameterName, itemArgumentNames);

      // The with-state partial overloads carry both the state parameter and the 'default' callback, so 'default'
      // must also avoid the (possibly renamed) state parameter name.
      var namesTakenByDefault = new HashSet<string>(itemArgumentNames, StringComparer.Ordinal) { _switchMapStateArgumentName };
      _switchMapDefaultArgumentName = StringBuilderExtensions.MakeNonCollidingParameterName("default", namesTakenByDefault);

      _keyComparerIsKnownToSupportAlternateLookup = _state.Settings.KeyMemberEqualityComparerAccessor is not { } keyComparerAccessor
                                                   || keyComparerAccessor.StartsWith(Constants.ComparerAccessor.NAMESPACE_PREFIX, StringComparison.Ordinal);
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

      GenerateEnum(cancellationToken);

      _sb.RenderContainingTypesEnd(_state.ContainingTypes);

      if (hasNamespace)
      {
         _sb.Append(@"
}");
      }

      _sb.Append(@"
");
   }

   private void GenerateEnum(CancellationToken cancellationToken)
   {
      var isGeneric = !_state.GenericParameters.IsDefaultOrEmpty || _state.ContainingTypes.Any(ct => !ct.GenericParameters.IsDefaultOrEmpty);

      if (!ReferenceEquals(_state.KeyMember, null) && !isGeneric)
      {
         _sb.Append(@"
   [global::System.ComponentModel.TypeConverter(typeof(global::Thinktecture.ThinktectureTypeConverter<").AppendTypeFullyQualified(_state).Append(", ").AppendTypeFullyQualified(_state.KeyMember).Append(", ").AppendTypeFullyQualified(_state.ValidationError).Append(">))]");
      }

      _sb.Append(@"
   [global::System.Diagnostics.CodeAnalysis.SuppressMessage(""ThinktectureRuntimeExtensionsAnalyzer"", ""TTRESG1000:Internal Thinktecture.Runtime.Extensions API usage"")]
   ");

      if (!_state.HasDerivedTypes)
         _sb.Append("sealed ");

      _sb.Append("partial ").AppendTypeKind(_state).Append(" ").Append(_state.Name).AppendGenericTypeParameters(_state).Append(@" :
      global::Thinktecture.Internal.IMetadataOwner,");

      if (!ReferenceEquals(_state.KeyMember, null))
      {
         _sb.Append(@"
      global::Thinktecture.ISmartEnum<").AppendTypeFullyQualified(_state.KeyMember).Append(", ").AppendTypeFullyQualified(_state).Append(", ").AppendTypeFullyQualified(_state.ValidationError).Append(">,");

         if (_state.KeyMember.IsString())
         {
            _sb.Append(@"
#if NET9_0_OR_GREATER
      global::Thinktecture.IObjectFactory<").AppendTypeFullyQualified(_state).Append(", global::System.ReadOnlySpan<char>, ").AppendTypeFullyQualified(_state.ValidationError).Append(@">,
      global::Thinktecture.IConvertible<global::System.ReadOnlySpan<char>>,
#endif");
         }
      }

      _sb.Append(@"
      global::System.IEquatable<").AppendTypeFullyQualifiedNullAnnotated(_state).Append(@">
   {");

      GenerateCustomDelegateTypes();

      if (!ReferenceEquals(_state.KeyMember, null))
      {
         _sb.Append(@"
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
      static global::Thinktecture.Internal.Metadata global::Thinktecture.Internal.IMetadataOwner.Metadata { get; }
         = new global::Thinktecture.Internal.Metadata.Keyed.SmartEnum(typeof(").AppendTypeFullyQualified(_state).Append(@"))
         {
            KeyType = typeof(").AppendTypeFullyQualified(_state.KeyMember).Append(@"),
            ValidationErrorType = typeof(").AppendTypeFullyQualified(_state.ValidationError).Append(@"),
            DisableSpanBasedJsonConversion = ").Append(_state.Settings.DisableSpanBasedJsonConversion ? "true" : "false").Append(@",
            Items = new global::System.Lazy<global::System.Collections.Generic.IReadOnlyList<global::Thinktecture.Internal.SmartEnumItemMetadata>>(
                     () => new global::System.Collections.Generic.List<global::Thinktecture.Internal.SmartEnumItemMetadata>(
                        global::System.Linq.Enumerable.Select(").AppendTypeFullyQualified(_state).Append(@".Items, (item, index) =>
                        {
                           string identifier = index switch
                           {");

         for (var i = 0; i < _state.Items.Count; i++)
         {
            var item = _state.Items[i];

            _sb.Append(@"
                              ").Append(i).Append(" => \"").Append(item.Name).Append("\", ");
         }

         _sb.Append(@"
                              _ => throw new global::System.ArgumentOutOfRangeException(nameof(index), $""Unknown item at index {index}."")
                           };

                           return new global::Thinktecture.Internal.SmartEnumItemMetadata
                           {
                              Key = item.").AppendIdentifier(_state.KeyMember.Name).Append(@",
                              Item = item,
                              Identifier = identifier
                           };
                        })).AsReadOnly()),
            ConvertToKey = static ").AppendTypeFullyQualified(_state.KeyMember).Append(" (").AppendTypeFullyQualified(_state).Append(" item) => item.").AppendIdentifier(_state.KeyMember.Name).Append(@",
            ConvertToKeyExpression = static ").AppendTypeFullyQualified(_state.KeyMember).Append(" (").AppendTypeFullyQualified(_state).Append(" item) => item.").AppendIdentifier(_state.KeyMember.Name).Append(@",
            GetKey = static object (object item) => ((").AppendTypeFullyQualified(_state).Append(")item).").AppendIdentifier(_state.KeyMember.Name).Append(@",
            ConvertFromKey = static ").AppendTypeFullyQualified(_state).Append(" (").AppendTypeFullyQualified(_state.KeyMember).Append(" key) => ").AppendTypeFullyQualified(_state).Append(@".Get(key),
            ConvertFromKeyExpression = static ").AppendTypeFullyQualified(_state).Append(" (").AppendTypeFullyQualified(_state.KeyMember).Append(" key) => ").AppendTypeFullyQualified(_state).Append(@".Get(key),
            TryGetFromKey =
               (object? key,
                out object? obj,
                [global::System.Diagnostics.CodeAnalysis.MaybeNullWhen(true)] out object error) =>
               {
                  if (key is ").AppendTypeFullyQualified(_state.KeyMember).Append(@" typedKey)
                  {
                     error = ").AppendTypeFullyQualified(_state).Append(@".Validate(typedKey, null, out var item)!;
                     obj = item;

                     return global::System.Object.ReferenceEquals(error, null);
                  }

                  obj = null;
                  error = global::Thinktecture.Internal.ValidationErrorCreator.CreateValidationError<").AppendTypeFullyQualified(_state.ValidationError).Append(@">($""There is no item of type '").AppendTypeMinimallyQualified(_state).Append(@"' with the key '{key}'."");

                  return false;
               }
         };

      private static readonly global::System.Lazy<Lookups> _lookups = new global::System.Lazy<Lookups>(GetLookups, global::System.Threading.LazyThreadSafetyMode.ExecutionAndPublication);

      /// <summary>
      /// Gets all valid items.
      /// </summary>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      public static global::System.Collections.Generic.IReadOnlyList<").AppendTypeFullyQualified(_state).Append("> Items => _lookups.Value.List;");

         GenerateKeyMember(_sb, _state.KeyMember, true);
      }
      else
      {
         _sb.Append(@"
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
      static global::Thinktecture.Internal.Metadata global::Thinktecture.Internal.IMetadataOwner.Metadata { get; }
         = new global::Thinktecture.Internal.Metadata.KeylessSmartEnum(typeof(").AppendTypeFullyQualified(_state).Append(@"))
         {
            Items = new global::System.Lazy<global::System.Collections.Generic.IReadOnlyList<global::Thinktecture.Internal.KeylessSmartEnumItemMetadata>>(
                     () => new global::System.Collections.Generic.List<global::Thinktecture.Internal.KeylessSmartEnumItemMetadata>(
                        global::System.Linq.Enumerable.Select(").AppendTypeFullyQualified(_state).Append(@".Items, (item, index) =>
                        {
                           string identifier = index switch
                           {");

         for (var i = 0; i < _state.Items.Count; i++)
         {
            var item = _state.Items[i];

            _sb.Append(@"
                              ").Append(i).Append(" => \"").Append(item.Name).Append("\", ");
         }

         _sb.Append(@"
                              _ => throw new global::System.ArgumentOutOfRangeException(nameof(index), $""Unknown item at index {index}."")
                           };

                           return new global::Thinktecture.Internal.KeylessSmartEnumItemMetadata
                           {
                              Item = item,
                              Identifier = identifier
                           };
                        })).AsReadOnly()),
         };

      private static readonly global::System.Lazy<global::System.Collections.Generic.IReadOnlyList<").AppendTypeFullyQualified(_state).Append(@">> _items
                                             = new global::System.Lazy<global::System.Collections.Generic.IReadOnlyList<").AppendTypeFullyQualified(_state).Append(@">>(GetItems, global::System.Threading.LazyThreadSafetyMode.ExecutionAndPublication);

      /// <summary>
      /// Gets all valid items.
      /// </summary>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      public static global::System.Collections.Generic.IReadOnlyList<").AppendTypeFullyQualified(_state).Append("> Items => _items.Value;");
      }

      _sb.Append(@"

      private readonly int _hashCode;");

      if (_state.Items.Count != 0)
      {
         _sb.Append(@"
      private readonly global::Thinktecture.Internal.WriteOnceInt _itemIndex;");
      }

      cancellationToken.ThrowIfCancellationRequested();

      foreach (var method in _state.DelegateMethods)
      {
         _sb.Append(@"
      private readonly ").AppendDelegateType(method).Append(" _").AppendArgumentName(method.ArgumentName).Append(";");
      }

      GenerateConstructors();

      if (!ReferenceEquals(_state.KeyMember, null))
      {
         GenerateToValue(_state.KeyMember);

         if (_state.KeyMember.IsString())
            GenerateToValueForReadOnlySpanOfChar(_state.KeyMember);

         GenerateGet(_state.KeyMember);

         if (_state.KeyMember.IsString())
            GenerateGetForReadOnlySpanOfChar(_state.KeyMember);

         cancellationToken.ThrowIfCancellationRequested();

         GenerateTryGet(_state.KeyMember);

         if (_state.KeyMember.IsString())
            GenerateTryGetForReadOnlySpanOfChar(_state.KeyMember);

         GenerateValidate(_state.KeyMember);

         if (_state.KeyMember.IsString())
            GenerateValidateForReadOnlySpanOfChar(_state.KeyMember);

         GenerateConversionToKeyType(_state.KeyMember);
         GenerateConversionFromKeyType(_state.KeyMember);
      }

      GenerateEquals();

      cancellationToken.ThrowIfCancellationRequested();

      _sb.Append(@"

      /// <inheritdoc />
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public override bool Equals(object? other)
      {
         return other is ").AppendTypeFullyQualified(_state).Append(@" item && Equals(item);
      }

      /// <inheritdoc />
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public override int GetHashCode()
      {
         return _hashCode;
      }");

      if (!ReferenceEquals(_state.KeyMember, null) && !_state.Settings.SkipToString)
         GenerateToString(_state.KeyMember);

      GenerateDelegatedMethods();

      var hasSaneNumberOfItems = _state.Items.Count < 1000;

      if (hasSaneNumberOfItems && _state.Items.Count != 0)
      {
         if (_state.Settings.SwitchMethods != SwitchMapMethodsGeneration.None || _state.Settings.MapMethods != SwitchMapMethodsGeneration.None)
         {
            GenerateGetIndexMethod();
         }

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
      }

      if (!ReferenceEquals(_state.KeyMember, null))
      {
         GenerateGetLookups(_state.KeyMember);
      }
      else
      {
         GenerateGetItems();
      }

      _sb.Append(@"
   }");
   }

   private void GenerateGetIndexMethod()
   {
      _sb.Append(@"

      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
      private int GetItemIndex()
      {
         var index = _itemIndex.Value; // fast-path (may be stale)

         if (index >= 0)
            return index;

         _ = Items;
         return _itemIndex.ReadVolatile();
      }");
   }

   private void GenerateCustomDelegateTypes()
   {
      for (var i = 0; i < _state.DelegateMethods.Length; i++)
      {
         var method = _state.DelegateMethods[i];

         if (!method.NeedsCustomDelegate())
            continue;

         _sb.Append(@"
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      private delegate ").Append(method.ReturnType ?? "void").Append(" ").AppendDelegateType(method).Append("(");

         for (var j = 0; j < method.Parameters.Length; j++)
         {
            if (j > 0)
               _sb.Append(", ");

            var param = method.Parameters[j];

            _sb.AppendRefKindParameterPrefix(param.RefKind).Append(param.Type).Append(" ").AppendIdentifier(param.Name);
         }

         _sb.Append(");");
      }

      if (_state.DelegateMethods.Length > 0)
         _sb.AppendLine();
   }

   private void GenerateDelegatedMethods()
   {
      foreach (var method in _state.DelegateMethods)
      {
         _sb.Append(@"

      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      ").AppendAccessibility(method.Accessibility).Append(" partial ").Append(method.ReturnType ?? "void").Append(" ").AppendIdentifier(method.MethodName).Append("(");

         for (var i = 0; i < method.Parameters.Length; i++)
         {
            if (i > 0)
               _sb.Append(", ");

            var param = method.Parameters[i];
            _sb.AppendRefKindParameterPrefix(param.RefKind).Append(param.Type).Append(" ").AppendIdentifier(param.Name);
         }

         _sb.Append(@")
      {
         ");

         if (method.ReturnType != null)
            _sb.Append("return ");

         _sb.Append("_").AppendArgumentName(method.ArgumentName).Append("(");

         for (var i = 0; i < method.Parameters.Length; i++)
         {
            if (i > 0)
               _sb.Append(", ");

            var param = method.Parameters[i];
            _sb.AppendRefKindArgumentPrefix(param.RefKind).AppendIdentifier(param.Name);
         }

         _sb.Append(@");
      }");
      }
   }

   private void GenerateToString(KeyMemberState keyProperty)
   {
      _sb.Append(@"

      /// <inheritdoc />
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public override string").Append(keyProperty.IsToStringReturnTypeNullable ? "?" : null).Append(@" ToString()
      {
         return this.").AppendIdentifier(keyProperty.Name).Append(@".ToString();
      }");
   }

   private void GenerateSwitchForAction(bool withState, bool isPartially)
   {
      _sb.Append(@"

#pragma warning disable CS0436 // InstantHandleAttribute may come from a different assembly
      /// <summary>
      /// Executes an action depending on the current item.
      /// </summary>");

      if (withState)
      {
         _sb.Append(@"
      /// <param name=""").Append(_switchMapStateArgumentName).Append(@""">State to be passed to the callbacks.</param>");
      }

      if (isPartially)
      {
         _sb.Append(@"
      /// <param name=""").Append(_switchMapDefaultArgumentName).Append(@""">The action to execute if no item-specific action is provided.</param>");
      }

      for (var i = 0; i < _state.Items.Count; i++)
      {
         _sb.Append(@"
      /// <param name=""");

         var item = _state.Items[i];
         _sb.AppendArgumentName(item.ArgumentName);
         _sb.Append(@""">The action to execute if the current item is equal to <see cref=""").AppendIdentifier(item.Name).Append(@"""/>.</param>");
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

         _sb.AppendTypeFullyQualified(_state).Append(">? @").Append(_switchMapDefaultArgumentName).Append(" = null,");
      }

      for (var i = 0; i < _state.Items.Count; i++)
      {
         if (i != 0)
            _sb.Append(",");

         _sb.Append(@"
         [global::JetBrains.Annotations.InstantHandleAttribute] global::System.Action");

         if (withState)
            _sb.Append("<TState>");

         if (isPartially)
            _sb.Append('?');

         _sb.Append(' ').AppendEscaped(_state.Items[i].ArgumentName);

         if (isPartially)
            _sb.Append(" = null");
      }

      _sb.Append(")");

      if (withState)
      {
         _sb.Append(@"
#if NET9_0_OR_GREATER
		where TState : allows ref struct
#endif");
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
         switch (GetItemIndex())
         {");

      for (var i = 0; i < _state.Items.Count; i++)
      {
         _sb.Append(@"
            case ").Append(i).Append(":");

         if (isPartially)
         {
            _sb.Append(@"
               if (global::System.Object.ReferenceEquals(").AppendEscaped(_state.Items[i].ArgumentName).Append(@", null))
                  break;
");
         }

         _sb.Append(@"
               ").AppendEscaped(_state.Items[i].ArgumentName).Append("(");

         if (withState)
            _sb.AppendEscaped(_switchMapStateArgumentName);

         _sb.Append(@");
               return;");
      }

      _sb.Append(@"
            default:
               throw new global::System.InvalidOperationException(""The instance is not a known item of '").AppendTypeMinimallyQualified(_state).Append(@"'."");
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

   private void GenerateSwitchForFunc(bool withState, bool isPartially)
   {
      _sb.Append(@"

#pragma warning disable CS0436 // InstantHandleAttribute may come from a different assembly
      /// <summary>
      /// Executes a function depending on the current item.
      /// </summary>");

      if (withState)
      {
         _sb.Append(@"
      /// <param name=""").Append(_switchMapStateArgumentName).Append(@""">State to be passed to the callbacks.</param>");
      }

      if (isPartially)
      {
         _sb.Append(@"
      /// <param name=""").Append(_switchMapDefaultArgumentName).Append(@""">The function to execute if no item-specific action is provided.</param>");
      }

      for (var i = 0; i < _state.Items.Count; i++)
      {
         _sb.Append(@"
      /// <param name=""");

         var item = _state.Items[i];
         _sb.AppendArgumentName(item.ArgumentName);
         _sb.Append(@""">The function to execute if the current item is equal to <see cref=""").AppendIdentifier(item.Name).Append(@"""/>.</param>");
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

         _sb.AppendTypeFullyQualified(_state).Append(", TResult> @").Append(_switchMapDefaultArgumentName).Append(",");
      }

      for (var i = 0; i < _state.Items.Count; i++)
      {
         if (i != 0)
            _sb.Append(",");

         _sb.Append(@"
         ");

         _sb.Append("[global::JetBrains.Annotations.InstantHandleAttribute] global::System.Func<");

         if (withState)
            _sb.Append("TState, ");

         _sb.Append("TResult>");

         if (isPartially)
            _sb.Append('?');

         _sb.Append(' ').AppendEscaped(_state.Items[i].ArgumentName);

         if (isPartially)
            _sb.Append(" = null");
      }

      _sb.Append(@")
#if NET9_0_OR_GREATER
		   where TResult : allows ref struct");

      if (withState)
      {
         _sb.Append(@"
		   where TState : allows ref struct");
      }

      _sb.Append(@"
#endif
      {");

      GenerateIndexBasedFuncSwitchBody(withState, isPartially);

      _sb.Append(@"
      }
#pragma warning restore CS0436 // InstantHandleAttribute may come from a different assembly");
   }

   private void GenerateIndexBasedFuncSwitchBody(bool withState, bool isPartially)
   {
      _sb.Append(@"
         switch (GetItemIndex())
         {");

      for (var i = 0; i < _state.Items.Count; i++)
      {
         _sb.Append(@"
            case ").Append(i).Append(":");

         if (isPartially)
         {
            _sb.Append(@"
               if (global::System.Object.ReferenceEquals(").AppendEscaped(_state.Items[i].ArgumentName).Append(@", null))
                  break;
");
         }

         _sb.Append(@"
               return ").AppendEscaped(_state.Items[i].ArgumentName).Append("(");

         if (withState)
            _sb.AppendEscaped(_switchMapStateArgumentName);

         _sb.Append(");");
      }

      _sb.Append(@"
            default:
               throw new global::System.InvalidOperationException(""The instance is not a known item of '").AppendTypeMinimallyQualified(_state).Append(@"'."");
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

   private void GenerateMap(bool isPartially)
   {
      _sb.Append(@"

      /// <summary>
      /// Maps an item to an instance of type <typeparamref name=""TResult""/>.
      /// </summary>");

      if (isPartially)
      {
         _sb.Append(@"
      /// <param name=""").Append(_switchMapDefaultArgumentName).Append(@""">The instance to return if no value is provided for current item.</param>");
      }

      for (var i = 0; i < _state.Items.Count; i++)
      {
         var item = _state.Items[i];

         _sb.Append(@"
      /// <param name=""").AppendArgumentName(item.ArgumentName).Append(@""">The instance to return if the current item is equal to <see cref=""").AppendIdentifier(item.Name).Append(@"""/>.</param>");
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

      for (var i = 0; i < _state.Items.Count; i++)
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

         _sb.Append(" ").AppendEscaped(_state.Items[i].ArgumentName);

         if (isPartially)
            _sb.Append(" = default");
      }

      _sb.Append(@")
#if NET9_0_OR_GREATER
		   where TResult : allows ref struct
#endif
      {");

      GenerateIndexBasedMapSwitchBody(isPartially);

      _sb.Append(@"
      }");
   }

   private void GenerateIndexBasedMapSwitchBody(bool isPartially)
   {
      _sb.Append(@"
         switch (GetItemIndex())
         {");

      for (var i = 0; i < _state.Items.Count; i++)
      {
         _sb.Append(@"
            case ").Append(i).Append(":");

         if (isPartially)
         {
            _sb.Append(@"
               if (!").AppendEscaped(_state.Items[i].ArgumentName).Append(@".IsSet)
                  break;
");
         }

         _sb.Append(@"
               return ").AppendEscaped(_state.Items[i].ArgumentName);

         if (isPartially)
            _sb.Append(".Value");

         _sb.Append(";");
      }

      _sb.Append(@"
            default:
               throw new global::System.InvalidOperationException(""The instance is not a known item of '").AppendTypeMinimallyQualified(_state).Append(@"'."");
         }");

      if (isPartially)
      {
         _sb.Append(@"

         return @").Append(_switchMapDefaultArgumentName).Append(";");
      }
   }

   private void GenerateTryGet(KeyMemberState keyProperty)
   {
      var itemArgName = GetNonCollidingItemArgumentName(keyProperty);

      _sb.Append(@"

      /// <summary>
      /// Gets a valid enumeration item for provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/> if a valid item exists.
      /// </summary>
      /// <param name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@""">The identifier to return an enumeration item for.</param>
      /// <param name=""").Append(itemArgName).Append(@""">An instance of ").AppendTypeForXmlComment(_state).Append(@".</param>
      /// <returns><c>true</c> if a valid item with provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/> exists; <c>false</c> otherwise.</returns>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      public static bool TryGet([global::System.Diagnostics.CodeAnalysis.AllowNull] ").AppendTypeFullyQualified(keyProperty).Append(" ").AppendEscaped(keyProperty.ArgumentName).Append(", [global::System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out ").AppendTypeFullyQualified(_state).Append(" ").Append(itemArgName).Append(@")
      {");

      if (keyProperty.MayBeNull())
      {
         _sb.Append(@"
         if (").AppendNullCheckPrefix(keyProperty.IsReferenceType, keyProperty.IsNullableStruct).AppendEscaped(keyProperty.ArgumentName).AppendNullCheckSuffix(keyProperty.IsReferenceType, keyProperty.IsNullableStruct).Append(@")
         {
            ").Append(itemArgName).Append(@" = default;
            return false;
         }
");
      }

      _sb.Append(@"
         return _lookups.Value.Lookup.TryGetValue(").AppendEscaped(keyProperty.ArgumentName).Append(", out ").Append(itemArgName).Append(");");

      _sb.Append(@"
      }");
   }

   // The lookup methods use a fixed 'item' out-parameter/local. A user-configured KeyMemberName that renders
   // to the same identifier (e.g. "Item") would collide with it (CS0100/CS0136), so the fixed identifier is
   // renamed in that case, following the same approach as the 'provider' -> 'formatProvider' rename below.
   // Compare the RENDERED identifier, not the raw name: AppendArgumentName drops a leading underscore before a
   // letter, so a KeyMemberName like "_item" (the library's own private-field default naming) renders to "item"
   // and would otherwise slip past a raw-name comparison.
   private string GetNonCollidingItemArgumentName(KeyMemberState keyProperty)
   {
      return _sb.RendersToIdentifier(keyProperty.ArgumentName, "item") ? "resultItem" : "item";
   }

   private void GenerateTryGetForReadOnlySpanOfChar(KeyMemberState keyProperty)
   {
      var itemArgName = GetNonCollidingItemArgumentName(keyProperty);

      _sb.Append(@"

#if NET9_0_OR_GREATER
      /// <summary>
      /// Gets a valid enumeration item for provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/> if a valid item exists.
      /// </summary>
      /// <param name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@""">The identifier to return an enumeration item for.</param>
      /// <param name=""").Append(itemArgName).Append(@""">An instance of ").AppendTypeForXmlComment(_state).Append(@".</param>
      /// <returns><c>true</c> if a valid item with provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/> exists; <c>false</c> otherwise.</returns>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      public static bool TryGet(global::System.ReadOnlySpan<char> ").AppendEscaped(keyProperty.ArgumentName).Append(", [global::System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out ").AppendTypeFullyQualified(_state).Append(" ").Append(itemArgName).Append(@")
      {");

      if (_keyComparerIsKnownToSupportAlternateLookup)
      {
         _sb.Append(@"
         return _lookups.Value.AlternateLookup.TryGetValue(").AppendEscaped(keyProperty.ArgumentName).Append(", out ").Append(itemArgName).Append(@");");
      }
      else
      {
         _sb.Append(@"
         var lookups = _lookups.Value;

         // The alternate lookup is available only when the key equality comparer implements
         // IAlternateEqualityComparer<ReadOnlySpan<char>, string>. For a hand-written comparer that does not,
         // fall back to the string-keyed lookup (allocating a string) so the type stays usable.
         if (lookups.AlternateLookup is { } alternateLookup)
            return alternateLookup.TryGetValue(").AppendEscaped(keyProperty.ArgumentName).Append(", out ").Append(itemArgName).Append(@");

         return lookups.Lookup.TryGetValue(").AppendEscaped(keyProperty.ArgumentName).Append(".ToString(), out ").Append(itemArgName).Append(@");");
      }

      _sb.Append(@"
      }
#endif");
   }

   private void GenerateValidate(KeyMemberState keyProperty)
   {
      // Compare the RENDERED identifier, not the raw name: AppendArgumentName drops a leading underscore before a
      // letter, so a KeyMemberName like "_provider" renders to "provider" and would otherwise slip past a raw-name comparison.
      var providerArgumentName = _sb.RendersToIdentifier(keyProperty.ArgumentName, "provider") ? "formatProvider" : "provider";
      var itemArgName = GetNonCollidingItemArgumentName(keyProperty);

      _sb.Append(@"

      /// <summary>
      /// Validates the provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/> and returns a valid enumeration item if found.
      /// </summary>
      /// <param name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@""">The identifier to return an enumeration item for.</param>
      /// <param name=""").Append(providerArgumentName).Append(@""">An object that provides culture-specific formatting information.</param>
      /// <param name=""").Append(itemArgName).Append(@""">An instance of ").AppendTypeForXmlComment(_state).Append(@".</param>
      /// <returns><c>null</c> if a valid item with provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/> exists; ").AppendTypeFullyQualifiedForXmlComment(_state.ValidationError).Append(@" with an error message otherwise.</returns>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      public static ").AppendTypeFullyQualified(_state.ValidationError).Append("? Validate([global::System.Diagnostics.CodeAnalysis.AllowNull] ").AppendTypeFullyQualified(keyProperty).Append(" ").AppendEscaped(keyProperty.ArgumentName).Append(", global::System.IFormatProvider? ").AppendEscaped(providerArgumentName).Append(", [global::System.Diagnostics.CodeAnalysis.MaybeNull] out ").AppendTypeFullyQualified(_state).Append(" ").Append(itemArgName).Append(@")
      {
         if(").AppendTypeFullyQualified(_state).Append(".TryGet(").AppendEscaped(keyProperty.ArgumentName).Append(", out ").Append(itemArgName).Append(@"))
         {
            return null;
         }
         else
         {
            return global::Thinktecture.Internal.ValidationErrorCreator.CreateValidationError<").AppendTypeFullyQualified(_state.ValidationError).Append(@">($""There is no item of type '").AppendTypeMinimallyQualified(_state).Append("' with the identifier '{").AppendEscaped(keyProperty.ArgumentName).Append(@"}'."");
         }
      }");
   }

   private void GenerateValidateForReadOnlySpanOfChar(KeyMemberState keyProperty)
   {
      // Compare the RENDERED identifier, not the raw name: AppendArgumentName drops a leading underscore before a
      // letter, so a KeyMemberName like "_provider" renders to "provider" and would otherwise slip past a raw-name comparison.
      var providerArgumentName = _sb.RendersToIdentifier(keyProperty.ArgumentName, "provider") ? "formatProvider" : "provider";
      var itemArgName = GetNonCollidingItemArgumentName(keyProperty);

      _sb.Append(@"

#if NET9_0_OR_GREATER
      /// <summary>
      /// Validates the provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/> and returns a valid enumeration item if found.
      /// </summary>
      /// <param name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@""">The identifier to return an enumeration item for.</param>
      /// <param name=""").Append(providerArgumentName).Append(@""">An object that provides culture-specific formatting information.</param>
      /// <param name=""").Append(itemArgName).Append(@""">An instance of ").AppendTypeForXmlComment(_state).Append(@".</param>
      /// <returns><c>null</c> if a valid item with provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/> exists; ").AppendTypeFullyQualifiedForXmlComment(_state.ValidationError).Append(@" with an error message otherwise.</returns>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      public static ").AppendTypeFullyQualified(_state.ValidationError).Append("? Validate(global::System.ReadOnlySpan<char> ").AppendEscaped(keyProperty.ArgumentName).Append(", global::System.IFormatProvider? ").AppendEscaped(providerArgumentName).Append(", [global::System.Diagnostics.CodeAnalysis.MaybeNull] out ").AppendTypeFullyQualified(_state).Append(" ").Append(itemArgName).Append(@")
      {
         if(").AppendTypeFullyQualified(_state).Append(".TryGet(").AppendEscaped(keyProperty.ArgumentName).Append(", out ").Append(itemArgName).Append(@"))
         {
            return null;
         }
         else
         {
            return global::Thinktecture.Internal.ValidationErrorCreator.CreateValidationError<").AppendTypeFullyQualified(_state.ValidationError).Append(@">($""There is no item of type '").AppendTypeMinimallyQualified(_state).Append("' with the identifier '{").AppendEscaped(keyProperty.ArgumentName).Append(@"}'."");
         }
      }
#endif");
   }

   private void GenerateConversionToKeyType(KeyMemberState keyProperty)
   {
      if (keyProperty.IsInterface
          || keyProperty.SpecialType == SpecialType.System_Object
          || _state.Settings.ConversionToKeyMemberType == ConversionOperatorsGeneration.None)
         return;

      _sb.Append(@"

      /// <summary>
      /// ").Append(_state.Settings.ConversionToKeyMemberType == ConversionOperatorsGeneration.Implicit ? "Implicit" : "Explicit").Append(" conversion to the type ").AppendMemberTypeForXmlComment(keyProperty).Append(@".
      /// </summary>
      /// <param name=""item"">Item to convert.</param>
      /// <returns>The ").AppendTypeForXmlComment(_state, (keyProperty.Name, ".")).Append(@" of provided <paramref name=""item""/> or <c>default</c> if <paramref name=""item""/> is <c>null</c>.</returns>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      [return: global::System.Diagnostics.CodeAnalysis.NotNullIfNotNull(""item"")]
      public static ").AppendConversionOperator(_state.Settings.ConversionToKeyMemberType).Append(" operator ").AppendTypeFullyQualifiedNullAnnotated(keyProperty).Append("(").AppendTypeFullyQualifiedNullAnnotated(_state).Append(@" item)
      {
         return global::System.Object.ReferenceEquals(item, null) ? default : item.").AppendIdentifier(keyProperty.Name).Append(@";
      }");
   }

   private void GenerateConversionFromKeyType(KeyMemberState keyProperty)
   {
      if (keyProperty.IsInterface
          || keyProperty.SpecialType == SpecialType.System_Object
          || _state.Settings.ConversionFromKeyMemberType == ConversionOperatorsGeneration.None)
         return;

      _sb.Append(@"

      /// <summary>
      /// ").Append(_state.Settings.ConversionFromKeyMemberType == ConversionOperatorsGeneration.Implicit ? "Implicit" : "Explicit").Append(" conversion from the type ").AppendMemberTypeForXmlComment(keyProperty).Append(@".
      /// </summary>
      /// <param name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@""">Value to convert.</param>
      /// <returns>An instance of ").AppendTypeForXmlComment(_state).Append(@" if the <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/> is a known item.</returns>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]");

      if (keyProperty.MayBeNull())
      {
         _sb.Append(@"
      [return: global::System.Diagnostics.CodeAnalysis.NotNullIfNotNull(""").AppendArgumentName(keyProperty.ArgumentName).Append(@""")]");
      }

      _sb.Append(@"
      public static ").AppendConversionOperator(_state.Settings.ConversionFromKeyMemberType).Append(" operator ").AppendTypeFullyQualified(_state, nullable: keyProperty.MayBeNull()).Append("(").AppendTypeFullyQualifiedNullAnnotated(keyProperty).Append(" ").AppendEscaped(keyProperty.ArgumentName).Append(@")
      {
         return ").AppendTypeFullyQualified(_state).Append(".").Append(Constants.Methods.GET).Append("(").AppendEscaped(keyProperty.ArgumentName).Append(@");
      }");
   }

   private void GenerateEquals()
   {
      _sb.Append(@"

      /// <inheritdoc />
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      public bool Equals(").AppendTypeFullyQualifiedNullAnnotated(_state).Append(@" other)
      {
         return global::System.Object.ReferenceEquals(this, other);
      }");
   }

   private void GenerateGetLookups(KeyMemberState keyMember)
   {
      var totalNumberOfItems = _state.Items.Count;

      _sb.Append(@"

      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      private static Lookups GetLookups()
      {
         var lookup = new global::System.Collections.Generic.Dictionary<").AppendTypeFullyQualified(keyMember).Append(", ").AppendTypeFullyQualified(_state).Append(">(").Append(totalNumberOfItems);

      if (!ReferenceEquals(_state.Settings.KeyMemberEqualityComparerAccessor, null))
      {
         _sb.Append(", ").Append(_state.Settings.KeyMemberEqualityComparerAccessor).Append(".EqualityComparer");
      }
      else if (keyMember.IsString())
      {
         _sb.Append(", global::System.StringComparer.OrdinalIgnoreCase");
      }

      _sb.Append(@");
         var list = new global::System.Collections.Generic.List<").AppendTypeFullyQualified(_state).Append(">(").Append(totalNumberOfItems).Append(");");

      if (_state.Items.Count > 0)
      {
         _sb.Append(@"

         void AddItem(").AppendTypeFullyQualified(_state).Append(@" item, string itemName)
         {
            if (global::System.Object.ReferenceEquals(item, null))
               throw new global::System.ArgumentNullException($""The item \""{itemName}\"" of type \""").AppendTypeMinimallyQualified(_state).Append(@"\"" must not be null."");
");

         if (keyMember.MayBeNull())
         {
            _sb.Append(@"
            if (").AppendNullCheckPrefix(keyMember.IsReferenceType, keyMember.IsNullableStruct).Append("item.").AppendIdentifier(keyMember.Name).AppendNullCheckSuffix(keyMember.IsReferenceType, keyMember.IsNullableStruct).Append(@")
               throw new global::System.ArgumentException($""The \""").Append(keyMember.Name).Append(@"\"" of the item \""{itemName}\"" of type \""").AppendTypeMinimallyQualified(_state).Append(@"\"" must not be null."");
");
         }

         _sb.Append(@"
            if (lookup.ContainsKey(item.").AppendIdentifier(keyMember.Name).Append(@"))
               throw new global::System.ArgumentException($""The type \""").AppendTypeMinimallyQualified(_state).Append(@"\"" has multiple items with the identifier \""{item.").AppendIdentifier(keyMember.Name).Append(@"}\""."");

            lookup.Add(item.").AppendIdentifier(keyMember.Name).Append(@", item);
            item._itemIndex.Set(list.Count);
            list.Add(item);
         }
");

         for (var i = 0; i < _state.Items.Count; i++)
         {
            var itemName = _state.Items[i].Name;

            _sb.Append(@"
         AddItem(@").Append(itemName).Append(", nameof(@").Append(itemName).Append("));");
         }
      }

      _sb.Append(@"

#if NET8_0_OR_GREATER
         var frozenDictionary = global::System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary(lookup");

      if (!ReferenceEquals(_state.Settings.KeyMemberEqualityComparerAccessor, null))
      {
         _sb.Append(", ").Append(_state.Settings.KeyMemberEqualityComparerAccessor).Append(".EqualityComparer");
      }
      else if (keyMember.IsString())
      {
         _sb.Append(", global::System.StringComparer.OrdinalIgnoreCase");
      }

      _sb.Append(");");

      if (keyMember.IsString())
      {
         _sb.Append(@"
#if NET9_0_OR_GREATER
         return new Lookups(frozenDictionary, ");

         _sb.Append(_keyComparerIsKnownToSupportAlternateLookup
                       ? "frozenDictionary.GetAlternateLookup<global::System.ReadOnlySpan<char>>()"
                       : "frozenDictionary.TryGetAlternateLookup<global::System.ReadOnlySpan<char>>(out var alternateLookup) ? alternateLookup : null");

         _sb.Append(@", list.AsReadOnly());
#else
         return new Lookups(frozenDictionary, list.AsReadOnly());
#endif");
      }
      else
      {
         _sb.Append(@"
         return new Lookups(frozenDictionary, list.AsReadOnly());");
      }

      _sb.Append(@"
#else
         return new Lookups(lookup, list.AsReadOnly());
#endif
      }

      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      private readonly record struct Lookups(
         global::System.Collections.Generic.IReadOnlyDictionary<").AppendTypeFullyQualified(keyMember).Append(", ").AppendTypeFullyQualified(_state).Append("> Lookup,");

      if (keyMember.IsString())
      {
         _sb.Append(@"
#if NET9_0_OR_GREATER
         global::System.Collections.Frozen.FrozenDictionary<string, ").AppendTypeFullyQualified(_state).Append(">.AlternateLookup<global::System.ReadOnlySpan<char>>");

         if (!_keyComparerIsKnownToSupportAlternateLookup)
            _sb.Append("?");

         _sb.Append(@" AlternateLookup,
#endif");
      }

      _sb.Append(@"
         global::System.Collections.Generic.IReadOnlyList<").AppendTypeFullyQualified(_state).Append("> List);");
   }

   private void GenerateGetItems()
   {
      var totalNumberOfItems = _state.Items.Count;

      _sb.Append(@"

      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      private static global::System.Collections.Generic.IReadOnlyList<").AppendTypeFullyQualified(_state).Append(@"> GetItems()
      {
         var list = new global::System.Collections.Generic.List<").AppendTypeFullyQualified(_state).Append(">(").Append(totalNumberOfItems).Append(");");

      if (_state.Items.Count > 0)
      {
         _sb.Append(@"

         void AddItem(").AppendTypeFullyQualified(_state).Append(@" item, string itemName)
         {
            if (global::System.Object.ReferenceEquals(item, null))
               throw new global::System.ArgumentNullException($""The item \""{itemName}\"" of type \""").AppendTypeMinimallyQualified(_state).Append(@"\"" must not be null."");

            item._itemIndex.Set(list.Count);
            list.Add(item);
         }
");

         for (var i = 0; i < _state.Items.Count; i++)
         {
            var itemName = _state.Items[i].Name;

            _sb.Append(@"
         AddItem(@").Append(itemName).Append(", nameof(@").Append(itemName).Append("));");
         }
      }

      _sb.Append(@"

         return list.AsReadOnly();
      }");
   }

   private void GenerateToValue(KeyMemberState keyProperty)
   {
      _sb.Append(@"

      /// <summary>
      /// Gets the identifier of the item.
      /// </summary>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
      ").AppendTypeFullyQualified(keyProperty).Append(" global::Thinktecture.IConvertible<").AppendTypeFullyQualified(keyProperty).Append(@">.ToValue()
      {
         return this.").AppendIdentifier(keyProperty.Name).Append(@";
      }");
   }

   private void GenerateToValueForReadOnlySpanOfChar(KeyMemberState keyProperty)
   {
      _sb.Append(@"

#if NET9_0_OR_GREATER
      /// <summary>
      /// Gets the identifier of the item.
      /// </summary>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      [global::System.Diagnostics.DebuggerNonUserCodeAttribute]
      [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
      global::System.ReadOnlySpan<char> global::Thinktecture.IConvertible<global::System.ReadOnlySpan<char>>.ToValue()
      {
         return this.").AppendIdentifier(keyProperty.Name).Append(@";
      }
#endif");
   }

   private void GenerateGet(KeyMemberState keyProperty)
   {
      var itemArgName = GetNonCollidingItemArgumentName(keyProperty);

      _sb.Append(@"

      /// <summary>
      /// Gets an enumeration item for provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/>.
      /// </summary>
      /// <param name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@""">The identifier to return an enumeration item for.</param>
      /// <returns>An instance of ").AppendTypeForXmlComment(_state).Append(@" if <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/> is not <c>null</c>; otherwise <c>null</c>.</returns>
      /// <exception cref=""Thinktecture.UnknownSmartEnumIdentifierException"">If there is no item with the provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/>.</exception>
      ").Append(GENERATED_CODE_ATTRIBUTE);

      if (keyProperty.MayBeNull())
      {
         _sb.Append(@"
      [return: global::System.Diagnostics.CodeAnalysis.NotNullIfNotNull(""").AppendArgumentName(keyProperty.ArgumentName).Append(@""")]");
      }

      _sb.Append(@"
      public static ").AppendTypeFullyQualified(_state, nullable: keyProperty.MayBeNull()).Append(" ").Append(Constants.Methods.GET).Append("(").AppendTypeFullyQualifiedNullAnnotated(keyProperty).Append(" ").AppendEscaped(keyProperty.ArgumentName).Append(@")
      {");

      if (keyProperty.MayBeNull())
      {
         _sb.Append(@"
         if (").AppendNullCheckPrefix(keyProperty.IsReferenceType, keyProperty.IsNullableStruct).AppendEscaped(keyProperty.ArgumentName).AppendNullCheckSuffix(keyProperty.IsReferenceType, keyProperty.IsNullableStruct).Append(@")
            return default;
");
      }

      _sb.Append(@"
         if (!_lookups.Value.Lookup.TryGetValue(").AppendEscaped(keyProperty.ArgumentName).Append(", out var ").Append(itemArgName).Append(@"))
         {
            throw new global::Thinktecture.UnknownSmartEnumIdentifierException(typeof(").AppendTypeFullyQualified(_state).Append("), ").AppendEscaped(keyProperty.ArgumentName).Append(@");
         }

         return ").Append(itemArgName).Append(@";
      }");
   }

   private void GenerateGetForReadOnlySpanOfChar(KeyMemberState keyProperty)
   {
      var itemArgName = GetNonCollidingItemArgumentName(keyProperty);

      _sb.Append(@"

#if NET9_0_OR_GREATER
      /// <summary>
      /// Gets an enumeration item for provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/>.
      /// </summary>
      /// <param name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@""">The identifier to return an enumeration item for.</param>
      /// <returns>An instance of ").AppendTypeForXmlComment(_state).Append(@" if <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/> is not <c>null</c>; otherwise <c>null</c>.</returns>
      /// <exception cref=""Thinktecture.UnknownSmartEnumIdentifierException"">If there is no item with the provided <paramref name=""").AppendArgumentName(keyProperty.ArgumentName).Append(@"""/>.</exception>
      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      public static ").AppendTypeFullyQualified(_state).Append(" ").Append(Constants.Methods.GET).Append("(global::System.ReadOnlySpan<char> ").AppendEscaped(keyProperty.ArgumentName).Append(@")
      {");

      if (_keyComparerIsKnownToSupportAlternateLookup)
      {
         _sb.Append(@"
         if (!_lookups.Value.AlternateLookup.TryGetValue(").AppendEscaped(keyProperty.ArgumentName).Append(", out var ").Append(itemArgName).Append(@"))");
      }
      else
      {
         _sb.Append(@"
         if (!TryGet(").AppendEscaped(keyProperty.ArgumentName).Append(", out var ").Append(itemArgName).Append(@"))");
      }

      _sb.Append(@"
         {
            throw new global::Thinktecture.UnknownSmartEnumIdentifierException(typeof(").AppendTypeFullyQualified(_state).Append("), ").AppendEscaped(keyProperty.ArgumentName).Append(@".ToString());
         }

         return ").Append(itemArgName).Append(@";
      }
#endif");
   }

   private void GenerateConstructors()
   {
      var ownCtorArgs = _state.AssignableInstanceFieldsAndProperties
                              .Where(p => !p.IsAbstract)
                              .Select(a => new ConstructorArgument(a.TypeFullyQualified, a.ArgumentName))
                              .ToList();

      if (_state.BaseType is null)
      {
         GenerateConstructor(ownCtorArgs, []);
         return;
      }

      var baseCtorArgs = _state.BaseType.Value.Constructors
                               .Select(ctor =>
                               {
                                  if (ctor.Arguments.Length == 0)
                                     return (IReadOnlyList<ConstructorArgument>)[];

                                  // Compare RENDERED identifiers, not raw names. An own argument drops a leading
                                  // underscore ("_value" renders to "value") while a base argument renders verbatim,
                                  // so a raw-name comparison misses the collision and the generated constructor ends
                                  // up with a duplicate parameter (CS0100).
                                  var takenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                                  if (!ReferenceEquals(_state.KeyMember, null))
                                     takenNames.Add(StringBuilderExtensions.RenderArgumentName(_state.KeyMember.ArgumentName));

                                  for (var i = 0; i < ownCtorArgs.Count; i++)
                                     takenNames.Add(StringBuilderExtensions.RenderArgumentName(ownCtorArgs[i].ArgumentName));

                                  // The delegate-method parameters are appended to the same constructor signature,
                                  // so their rendered names must be reserved as well; otherwise a base argument that
                                  // renders to the same identifier is not renamed and the constructor fails with CS0100.
                                  for (var i = 0; i < _state.DelegateMethods.Length; i++)
                                     takenNames.Add(StringBuilderExtensions.RenderArgumentName(_state.DelegateMethods[i].ArgumentName));

                                  return ctor.Arguments
                                             .Select(a =>
                                             {
                                                var argName = a.ArgumentName;
                                                var counter = 0;

                                                // rename the argument name if its rendered form collides with another argument
                                                while (!takenNames.Add(StringBuilderExtensions.RenderArgumentName(argName)))
                                                {
                                                   counter++;
                                                   argName = ArgumentName.Create($"{a.ArgumentName.Name}{counter.ToString(CultureInfo.InvariantCulture)}", a.ArgumentName.RenderAsIs);
                                                }

                                                return new ConstructorArgument(a.TypeFullyQualified, argName);
                                             }).ToList();
                               })
                               .Distinct(ConstructorArgumentsComparer.Instance)
                               .ToList();

      foreach (var baseArgs in baseCtorArgs)
      {
         GenerateConstructor(ownCtorArgs.Concat(baseArgs).ToList(), baseArgs);
      }
   }

   private void GenerateConstructor(
      IReadOnlyList<ConstructorArgument> ctorArgs,
      IReadOnlyList<ConstructorArgument> baseCtorArgs)
   {
      bool hasArguments;

      _sb.Append(@"

      ").Append(GENERATED_CODE_ATTRIBUTE).Append(@"
      private ").Append(_state.Name).Append("(");

      if (!ReferenceEquals(_state.KeyMember, null))
      {
         hasArguments = true;
         _sb.Append(@"
         ").AppendTypeFullyQualified(_state.KeyMember).Append(" ").AppendEscaped(_state.KeyMember.ArgumentName);
      }
      else
      {
         hasArguments = false;
      }

      for (var i = 0; i < ctorArgs.Count; i++)
      {
         if (hasArguments || i != 0)
            _sb.Append(",");

         var member = ctorArgs[i];
         hasArguments = true;

         _sb.Append(@"
         ").AppendTypeFullyQualified(member).Append(" ").AppendEscaped(member.ArgumentName);
      }

      if (_state.DelegateMethods.Length > 0)
      {
         for (var i = 0; i < _state.DelegateMethods.Length; i++)
         {
            var method = _state.DelegateMethods[i];

            if (hasArguments || i != 0)
               _sb.Append(",");

            _sb.Append(@"
         ").AppendDelegateType(method).Append(" ").AppendEscaped(method.ArgumentName);
         }
      }

      _sb.Append(")");

      if (baseCtorArgs.Count > 0)
      {
         _sb.Append(@"
         : base(");

         for (var i = 0; i < baseCtorArgs.Count; i++)
         {
            if (i != 0)
               _sb.Append(", ");

            _sb.AppendEscaped(baseCtorArgs[i].ArgumentName);
         }

         _sb.Append(")");
      }

      _sb.Append(@"
      {");

      GeneratedValidateConstructorArgumentsCall(ctorArgs);

      _sb.Append(@"
");

      if (!ReferenceEquals(_state.KeyMember, null))
      {
         if (_state.KeyMember.MayBeNull())
         {
            _sb.Append(@"
         if (").AppendNullCheckPrefix(_state.KeyMember.IsReferenceType, _state.KeyMember.IsNullableStruct).AppendEscaped(_state.KeyMember.ArgumentName).AppendNullCheckSuffix(_state.KeyMember.IsReferenceType, _state.KeyMember.IsNullableStruct).Append(@")
            throw new global::System.ArgumentNullException(nameof(").AppendEscaped(_state.KeyMember.ArgumentName).Append(@"));
");
         }

         _sb.Append(@"
         this.").AppendIdentifier(_state.KeyMember.Name).Append(" = ").AppendEscaped(_state.KeyMember.ArgumentName).Append(";");
      }

      foreach (var memberInfo in _state.AssignableInstanceFieldsAndProperties.Where(p => !p.IsAbstract))
      {
         _sb.Append(@"
         this.").AppendIdentifier(memberInfo.Name).Append(" = ").AppendEscaped(memberInfo.ArgumentName).Append(";");
      }

      if (_state.DelegateMethods.Length > 0)
      {
         foreach (var method in _state.DelegateMethods)
         {
            _sb.Append(@"
         this._").AppendArgumentName(method.ArgumentName).Append(" = ").AppendEscaped(method.ArgumentName).Append(";");
         }
      }

      if (_state.Items.Count != 0)
      {
         _sb.Append(@"
         this._itemIndex = new global::Thinktecture.Internal.WriteOnceInt();");
      }

      if (!ReferenceEquals(_state.KeyMember, null))
      {
         _sb.Append(@"
         this._hashCode = ");

         if (!ReferenceEquals(_state.Settings.KeyMemberEqualityComparerAccessor, null))
         {
            _sb.Append(_state.Settings.KeyMemberEqualityComparerAccessor).Append(".EqualityComparer.GetHashCode(").AppendEscaped(_state.KeyMember.ArgumentName).Append(")");
         }
         else if (_state.KeyMember.IsString())
         {
            _sb.Append("global::System.StringComparer.OrdinalIgnoreCase.GetHashCode(").AppendEscaped(_state.KeyMember.ArgumentName).Append(")");
         }
         else
         {
            _sb.AppendEscaped(_state.KeyMember.ArgumentName).Append(".GetHashCode()");
         }

         _sb.Append(";");
      }
      else
      {
         _sb.Append(@"
         this._hashCode = base.GetHashCode();");
      }

      _sb.Append(@"
      }

      static partial void ValidateConstructorArguments(");

      if (!ReferenceEquals(_state.KeyMember, null))
      {
         hasArguments = true;
         _sb.Append(@"
         ref ").AppendTypeFullyQualified(_state.KeyMember).Append(" ").AppendEscaped(_state.KeyMember.ArgumentName);
      }
      else
      {
         hasArguments = false;
      }

      for (var i = 0; i < ctorArgs.Count; i++)
      {
         if (hasArguments || i != 0)
            _sb.Append(",");

         var members = ctorArgs[i];
         hasArguments = true;

         _sb.Append(@"
         ref ").AppendTypeFullyQualified(members).Append(" ").AppendEscaped(members.ArgumentName);
      }

      _sb.Append(");");
   }

   private void GeneratedValidateConstructorArgumentsCall(IReadOnlyList<ConstructorArgument> ctorArgs)
   {
      bool hasArguments;

      _sb.Append(@"
         ValidateConstructorArguments(");

      if (!ReferenceEquals(_state.KeyMember, null))
      {
         hasArguments = true;
         _sb.Append(@"
            ref ").AppendEscaped(_state.KeyMember.ArgumentName);
      }
      else
      {
         hasArguments = false;
      }

      for (var i = 0; i < ctorArgs.Count; i++)
      {
         if (hasArguments || i != 0)
            _sb.Append(",");

         var members = ctorArgs[i];
         hasArguments = true;

         _sb.Append(@"
            ref ").AppendEscaped(members.ArgumentName);
      }

      _sb.Append(");");
   }

   private readonly record struct ConstructorArgument(string TypeFullyQualified, ArgumentName ArgumentName) : ITypeFullyQualified;

   private sealed class ConstructorArgumentsComparer : IEqualityComparer<IReadOnlyList<ConstructorArgument>>
   {
      public static readonly ConstructorArgumentsComparer Instance = new();

      public bool Equals(IReadOnlyList<ConstructorArgument>? x, IReadOnlyList<ConstructorArgument>? y)
      {
         if (ReferenceEquals(x, null))
            return ReferenceEquals(y, null);

         if (ReferenceEquals(y, null))
            return false;

         if (x.Count != y.Count)
            return false;

         for (var i = 0; i < x.Count; i++)
         {
            var arg = x[i];
            var otherArg = y[i];

            if (arg.TypeFullyQualified != otherArg.TypeFullyQualified)
               return false;
         }

         return true;
      }

      public int GetHashCode(IReadOnlyList<ConstructorArgument> args)
      {
         return args.Count;
      }
   }
}
