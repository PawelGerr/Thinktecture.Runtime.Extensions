using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Simplification;
using Microsoft.CodeAnalysis.Text;

namespace Thinktecture.CodeAnalysis.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ThinktectureRuntimeExtensionsCodeFixProvider))]
public sealed class ThinktectureRuntimeExtensionsCodeFixProvider : CodeFixProvider
{
   private const string _MAKE_PARTIAL = "Make the type partial";
   private const string _MAKE_METHOD_PARTIAL = "Make the method partial";
   private const string _MAKE_MEMBER_PUBLIC = "Make the member public";
   private const string _MAKE_MEMBER_REQUIRED = "Make the member required";
   private const string _MAKE_FIELD_READONLY = "Make the field read-only";
   private const string _REMOVE_PROPERTY_SETTER = "Remove property setter";
   private const string _MAKE_INIT_PRIVATE = "Make init private";
   private const string _MAKE_TYPE_PRIVATE = "Make type private";
   private const string _MAKE_TYPE_PUBLIC = "Make type public";
   private const string _SEAL_CLASS = "Seal class";
   private const string _DEFINE_VALUE_OBJECT_EQUALITY_COMPARER = "Define Value Object equality comparer";
   private const string _DEFINE_VALUE_OBJECT_COMPARER = "Define Value Object comparer";
   private const string _ALIGN_COMPARISON_EQUALITY_OPERATORS = "Align comparison/equality operators";
   private const string _GENERATE_VALIDATE_METHOD = "Generate Validate method";
   private const string _GENERATE_TO_VALUE_METHOD = "Generate ToValue method";
   private const string _MAKE_LAMBDA_STATIC = "Make lambdas static";
   private const string _ADD_NOTNULL_CONSTRAINT = "Add 'notnull' constraint";
   private const string _REPLACE_ABSTRACT_WITH_CLOSED = "Replace 'abstract' with 'closed'";

   private const string _USE_REGULAR_UNION_ATTRIBUTE = "Replace with 'RegularUnion'";
   private const string _USE_AD_HOC_UNION_ATTRIBUTE = "Replace with 'AdHocUnion'";
   private const string _REPLACE_UNION_ATTRIBUTE = "Replace 'Union' attribute";

   private const string _SET_SKIP_CSHARP_UNION = "Set 'SkipCSharpUnion = true'";
   private const string _SET_SKIP_CSHARP_UNION_EQUIVALENCE_KEY = "TTRESG086_SetSkipCSharpUnion";

   /// <inheritdoc />
   public override ImmutableArray<string> FixableDiagnosticIds { get; } =
   [
      DiagnosticsDescriptors.TypeMustBePartial.Id,
      DiagnosticsDescriptors.SmartEnumItemMustBePublic.Id,
      DiagnosticsDescriptors.FieldMustBeReadOnly.Id,
      DiagnosticsDescriptors.PropertyMustBeReadOnly.Id,
      DiagnosticsDescriptors.InnerSmartEnumOnFirstLevelMustBePrivate.Id,
      DiagnosticsDescriptors.InnerSmartEnumOnNonFirstLevelMustBePublic.Id,
      DiagnosticsDescriptors.SmartEnumWithoutDerivedTypesMustBeSealed.Id,
      DiagnosticsDescriptors.InitAccessorMustBePrivate.Id,
      DiagnosticsDescriptors.StringBasedValueObjectNeedsEqualityComparer.Id,
      DiagnosticsDescriptors.ComplexValueObjectWithStringMembersNeedsDefaultEqualityComparer.Id,
      DiagnosticsDescriptors.ExplicitComparerWithoutEqualityComparer.Id,
      DiagnosticsDescriptors.ExplicitEqualityComparerWithoutComparer.Id,
      DiagnosticsDescriptors.MethodWithUseDelegateFromConstructorMustBePartial.Id,
      DiagnosticsDescriptors.UnionRecordMustBeSealed.Id,
      DiagnosticsDescriptors.MembersDisallowingDefaultValuesMustBeRequired.Id,
      DiagnosticsDescriptors.ComparisonAndEqualityOperatorsMismatch.Id,
      DiagnosticsDescriptors.ObjectFactoryMustImplementStaticValidateMethod.Id,
      DiagnosticsDescriptors.ObjectFactoryMustImplementToValueMethod.Id,
      DiagnosticsDescriptors.UseSwitchMapWithStaticLambda.Id,
      DiagnosticsDescriptors.TypeParamRefRequiresNotnullConstraint.Id,
      DiagnosticsDescriptors.AbstractModifierPreventsClosedRegularUnion.Id,
      DiagnosticsDescriptors.UseRecommendedUnionAttribute.Id,
      DiagnosticsDescriptors.AdHocUnionNotCompatibleWithCSharpUnion.Id,
   ];

   /// <inheritdoc />
   public override FixAllProvider GetFixAllProvider()
   {
      return WellKnownFixAllProviders.BatchFixer;
   }

   /// <inheritdoc />
   public override async Task RegisterCodeFixesAsync(CodeFixContext context)
   {
      var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

      if (ReferenceEquals(root, null))
         return;

      foreach (var diagnostic in context.Diagnostics)
      {
         CodeFixesContext? ctx = null;
         CodeFixesContext GetCodeFixesContext() => ctx ??= new CodeFixesContext(diagnostic, root);

         if (diagnostic.Id == DiagnosticsDescriptors.ComparisonAndEqualityOperatorsMismatch.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_ALIGN_COMPARISON_EQUALITY_OPERATORS, t => AlignComparisonEqualityOperatorsAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, t), _ALIGN_COMPARISON_EQUALITY_OPERATORS), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.TypeMustBePartial.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_MAKE_PARTIAL, _ => AddTypeModifierAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, SyntaxKind.PartialKeyword), _MAKE_PARTIAL), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.FieldMustBeReadOnly.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_MAKE_FIELD_READONLY, _ => AddTypeModifierAsync(context.Document, root, GetCodeFixesContext().FieldDeclaration, SyntaxKind.ReadOnlyKeyword), _MAKE_FIELD_READONLY), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.SmartEnumItemMustBePublic.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_MAKE_MEMBER_PUBLIC, _ => ChangeAccessibilityAsync(context.Document, root, GetCodeFixesContext().FieldDeclaration, SyntaxKind.PublicKeyword), _MAKE_MEMBER_PUBLIC), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.PropertyMustBeReadOnly.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_REMOVE_PROPERTY_SETTER, _ => RemovePropertySetterAsync(context.Document, root, GetCodeFixesContext().PropertyDeclaration), _REMOVE_PROPERTY_SETTER), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.InitAccessorMustBePrivate.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_MAKE_INIT_PRIVATE, _ => ChangeAccessibilityAsync(context.Document, root, GetCodeFixesContext().PropertyDeclaration?.AccessorList?.Accessors.FirstNodeOrDefault(a => a.IsKind(SyntaxKind.InitAccessorDeclaration)), SyntaxKind.PrivateKeyword), _MAKE_INIT_PRIVATE), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.InnerSmartEnumOnFirstLevelMustBePrivate.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_MAKE_TYPE_PRIVATE, _ => ChangeAccessibilityAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, SyntaxKind.PrivateKeyword), _MAKE_TYPE_PRIVATE), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.InnerSmartEnumOnNonFirstLevelMustBePublic.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_MAKE_TYPE_PUBLIC, _ => ChangeAccessibilityAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, SyntaxKind.PublicKeyword), _MAKE_TYPE_PUBLIC), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.SmartEnumWithoutDerivedTypesMustBeSealed.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_SEAL_CLASS, _ => ReplaceOrAddTypeModifierAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, SyntaxKind.AbstractKeyword, SyntaxKind.SealedKeyword), _SEAL_CLASS), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.StringBasedValueObjectNeedsEqualityComparer.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_DEFINE_VALUE_OBJECT_EQUALITY_COMPARER, t => AddKeyMemberEqualityComparerAttributeAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, t), _DEFINE_VALUE_OBJECT_EQUALITY_COMPARER), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.ComplexValueObjectWithStringMembersNeedsDefaultEqualityComparer.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_DEFINE_VALUE_OBJECT_EQUALITY_COMPARER, t => AddDefaultStringComparisonAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, t), _DEFINE_VALUE_OBJECT_EQUALITY_COMPARER), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.ExplicitComparerWithoutEqualityComparer.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_DEFINE_VALUE_OBJECT_EQUALITY_COMPARER, t => AddKeyMemberEqualityComparerAttributeAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, t), _DEFINE_VALUE_OBJECT_EQUALITY_COMPARER), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.ExplicitEqualityComparerWithoutComparer.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_DEFINE_VALUE_OBJECT_COMPARER, t => AddKeyMemberComparerAttributeAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, t), _DEFINE_VALUE_OBJECT_COMPARER), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.MethodWithUseDelegateFromConstructorMustBePartial.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_MAKE_METHOD_PARTIAL, _ => AddTypeModifierAsync(context.Document, root, GetCodeFixesContext().MethodDeclaration, SyntaxKind.PartialKeyword), _MAKE_METHOD_PARTIAL), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.UnionRecordMustBeSealed.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_SEAL_CLASS, _ => ReplaceOrAddTypeModifierAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, SyntaxKind.AbstractKeyword, SyntaxKind.SealedKeyword), _SEAL_CLASS), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.MembersDisallowingDefaultValuesMustBeRequired.Id)
         {
            // Adding 'required' modifies the whole field declaration; with multiple declarators it would
            // also make initialized siblings required (silent semantic change). Deliberate limitation:
            // no fix for multi-declarator fields -- the user splits the field manually.
            if (GetCodeFixesContext().MemberDeclaration is FieldDeclarationSyntax { Declaration.Variables.Count: > 1 })
               continue;

            context.RegisterCodeFix(CodeAction.Create(_MAKE_MEMBER_REQUIRED, _ => AddTypeModifierAsync(context.Document, root, GetCodeFixesContext().MemberDeclaration, SyntaxKind.RequiredKeyword), _MAKE_MEMBER_REQUIRED), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.ObjectFactoryMustImplementStaticValidateMethod.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_GENERATE_VALIDATE_METHOD, t => GenerateValidateMethodAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, t), _GENERATE_VALIDATE_METHOD), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.ObjectFactoryMustImplementToValueMethod.Id)
         {
            context.RegisterCodeFix(CodeAction.Create(_GENERATE_TO_VALUE_METHOD, t => GenerateToValueMethodAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, t), _GENERATE_TO_VALUE_METHOD), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.UseSwitchMapWithStaticLambda.Id)
         {
            var invocation = GetCodeFixesContext().InvocationExpressionSyntax;

            if (ReferenceEquals(invocation, null))
               continue;

            var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

            // Without a semantic model, or when the lambdas capture 'this', a ref local, or write to an outer
            // variable (TryGetCapturedVariables returns false in these cases), neither adding 'static' nor the
            // state overload produces compilable and behavior-preserving code, so no fix is offered.
            if (ReferenceEquals(semanticModel, null) || !TryGetCapturedVariables(semanticModel, invocation, out var captures))
               continue;

            if (captures.Count == 0)
            {
               // The lambdas capture nothing, so adding the 'static' modifier alone produces compilable code.
               context.RegisterCodeFix(CodeAction.Create(_MAKE_LAMBDA_STATIC, _ => MakeAllLambdasStaticAsync(context.Document, root, invocation), _MAKE_LAMBDA_STATIC), diagnostic);
            }
            // There are captures. Offer the state overload only if the method does not already have a state parameter
            // (first parameter is a type parameter TState in the original definition). Otherwise no compilable fix
            // exists, so none is offered.
            else if (semanticModel.GetSymbolInfo(invocation).Symbol is not IMethodSymbol { Parameters.Length: > 0 } methodSymbol
                     || methodSymbol.OriginalDefinition.Parameters[0].Type.TypeKind != TypeKind.TypeParameter)
            {
               context.RegisterCodeFix(CodeAction.Create(_MAKE_LAMBDA_STATIC, t => UseStateOverloadAsync(context.Document, invocation, captures, t), _MAKE_LAMBDA_STATIC), diagnostic);
            }
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.TypeParamRefRequiresNotnullConstraint.Id)
         {
            if (diagnostic.Properties.TryGetValue("TypeParamName", out var typeParamName) && !ReferenceEquals(typeParamName, null))
            {
               context.RegisterCodeFix(CodeAction.Create(_ADD_NOTNULL_CONSTRAINT, _ => AddNotnullConstraintAsync(context.Document, root, GetCodeFixesContext().TypeDeclaration, typeParamName), _ADD_NOTNULL_CONSTRAINT), diagnostic);
            }
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.AbstractModifierPreventsClosedRegularUnion.Id)
         {
            // The diagnostic is reported on the token 'abstract'.
            context.RegisterCodeFix(CodeAction.Create(_REPLACE_ABSTRACT_WITH_CLOSED, t => ReplaceAbstractWithClosedAsync(context.Document, diagnostic.Location.SourceSpan, t), _REPLACE_ABSTRACT_WITH_CLOSED), diagnostic);
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.UseRecommendedUnionAttribute.Id)
         {
            // The diagnostic is reported on the name of the attribute: 'Union', 'Union<string, int>', 'Thinktecture.Union', 'global::Thinktecture.UnionAttribute' or an alias.
            // Both titles share one equivalence key, so that one "fix all" replaces the attributes of regular unions and of ad hoc unions.
            if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true) is NameSyntax attributeName)
            {
               var title = GetSimpleName(attributeName) is GenericNameSyntax ? _USE_AD_HOC_UNION_ATTRIBUTE : _USE_REGULAR_UNION_ATTRIBUTE;
               context.RegisterCodeFix(CodeAction.Create(title, t => UseRecommendedUnionAttributeAsync(context.Document, root, attributeName, t), _REPLACE_UNION_ATTRIBUTE), diagnostic);
            }
         }
         else if (diagnostic.Id == DiagnosticsDescriptors.AdHocUnionNotCompatibleWithCSharpUnion.Id)
         {
            // The generator reports the diagnostic at the type identifier of the declaration that carries the ad hoc union attribute.
            var typeDeclaration = GetCodeFixesContext().TypeDeclaration;

            if (ReferenceEquals(typeDeclaration, null))
               continue;

            var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

            if (ReferenceEquals(semanticModel, null))
               continue;

            var adHocUnionAttribute = FindAdHocUnionAttribute(semanticModel, typeDeclaration, context.CancellationToken);

            if (ReferenceEquals(adHocUnionAttribute, null))
               continue;

            context.RegisterCodeFix(CodeAction.Create(_SET_SKIP_CSHARP_UNION, _ => SetSkipCSharpUnionAsync(context.Document, root, adHocUnionAttribute), _SET_SKIP_CSHARP_UNION_EQUIVALENCE_KEY), diagnostic);
         }
      }
   }

   private static AttributeSyntax? FindAdHocUnionAttribute(
      SemanticModel semanticModel,
      TypeDeclarationSyntax typeDeclaration,
      CancellationToken cancellationToken)
   {
      foreach (var attributeList in typeDeclaration.AttributeLists)
      {
         foreach (var attribute in attributeList.Attributes)
         {
            if (semanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is IMethodSymbol constructor
                && constructor.ContainingType.IsAdHocUnionAttribute())
               return attribute;
         }
      }

      return null;
   }

   private static Task<Document> SetSkipCSharpUnionAsync(
      Document document,
      SyntaxNode root,
      AttributeSyntax adHocUnionAttribute)
   {
      var newRoot = root.ReplaceNode(adHocUnionAttribute, adHocUnionAttribute.WithSkipCSharpUnion());

      return Task.FromResult(document.WithSyntaxRoot(newRoot));
   }

   private static SimpleNameSyntax? GetSimpleName(NameSyntax name)
   {
      return name switch
      {
         QualifiedNameSyntax qualifiedName => qualifiedName.Right,
         AliasQualifiedNameSyntax aliasQualifiedName => aliasQualifiedName.Name,
         SimpleNameSyntax simpleName => simpleName,
         _ => null
      };
   }

   private static async Task<Document> UseRecommendedUnionAttributeAsync(
      Document document,
      SyntaxNode root,
      NameSyntax attributeName,
      CancellationToken cancellationToken)
   {
      var simpleName = GetSimpleName(attributeName);

      if (ReferenceEquals(simpleName, null))
         return document;

      // A name with a type argument list is the generic attribute of an ad hoc union, a name without one is the attribute of a regular union.
      var genericName = simpleName as GenericNameSyntax;
      var newTypeName = ReferenceEquals(genericName, null) ? Constants.Attributes.Union.NAME_REGULAR : Constants.Attributes.Union.NAME_AD_HOC;

      // The new name keeps the suffix 'Attribute' when the old name had it: '[UnionAttribute]' becomes '[RegularUnionAttribute]', '[Union<string, int>]' becomes '[AdHocUnion<string, int>]'.
      const string suffix = "Attribute";
      var newIdentifier = simpleName.Identifier.ValueText.EndsWith(suffix, StringComparison.Ordinal)
                             ? newTypeName
                             : newTypeName.Substring(0, newTypeName.Length - suffix.Length);

      var newIdentifierToken = SyntaxFactory.Identifier(newIdentifier).WithTriviaFrom(simpleName.Identifier);
      NameSyntax newName = ReferenceEquals(genericName, null)
                              ? SyntaxFactory.IdentifierName(newIdentifierToken)
                              : genericName.WithIdentifier(newIdentifierToken);

      // A qualified name keeps its qualifier. An unqualified name stays unqualified only if the new attribute
      // is in scope. It is not in scope when 'UnionAttribute' was reachable through a using alias only.
      // In that case the name is fully qualified, and the simplifier reduces it to the shortest name that binds.
      // The name is also qualified when another type with the name and the arity of the new attribute is in scope,
      // because the unqualified name would be ambiguous (CS0104).
      if (ReferenceEquals(simpleName, attributeName))
      {
         var arity = genericName?.Arity ?? 0;
         var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
         var candidates = model?.LookupNamespacesAndTypes(attributeName.SpanStart, name: newTypeName) ?? [];
         var numberOfCandidates = 0;
         var isInScope = true;

         for (var i = 0; i < candidates.Length; i++)
         {
            if (candidates[i] is INamedTypeSymbol type && type.Arity != arity)
               continue;

            numberOfCandidates++;
            isInScope &= candidates[i] is INamedTypeSymbol attributeType && attributeType.IsAnyUnionAttribute();
         }

         if (numberOfCandidates == 0 || !isInScope)
         {
            var qualifiedName = SyntaxFactory.ParseName($"global::{Constants.Attributes.NAMESPACE}.{newIdentifier}");

            if (!ReferenceEquals(genericName, null))
               qualifiedName = ((QualifiedNameSyntax)qualifiedName).WithRight(genericName.WithIdentifier(SyntaxFactory.Identifier(newIdentifier)));

            newName = qualifiedName.WithTriviaFrom(attributeName)
                                   .WithAdditionalAnnotations(Simplifier.Annotation);
         }
      }

      return document.WithSyntaxRoot(root.ReplaceNode(simpleName, newName));
   }

   // Replaces the text of the token. Roslyn 5.0.0 has no syntax kind for 'closed', so the fix cannot create the token.
   private static async Task<Document> ReplaceAbstractWithClosedAsync(
      Document document,
      TextSpan abstractTokenSpan,
      CancellationToken cancellationToken)
   {
      var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);

      return document.WithText(text.Replace(abstractTokenSpan, Constants.Keywords.CLOSED));
   }

   private static Task<Document> AddTypeModifierAsync(
      Document document,
      SyntaxNode root,
      MemberDeclarationSyntax? declaration,
      SyntaxKind modifier)
   {
      if (ReferenceEquals(declaration, null))
         return Task.FromResult(document);

      var newModifier = SyntaxFactory.Token(modifier);
      var indexOfPartialKeyword = declaration.Modifiers.IndexOf(SyntaxKind.PartialKeyword);
      var newDeclaration = indexOfPartialKeyword < 0 ? declaration.AddModifiers(newModifier) : declaration.WithModifiers(declaration.Modifiers.Insert(indexOfPartialKeyword, newModifier));
      var newRoot = root.ReplaceNode(declaration, newDeclaration);
      var newDoc = document.WithSyntaxRoot(newRoot);

      return Task.FromResult(newDoc);
   }

   private static Task<Document> ReplaceOrAddTypeModifierAsync(
      Document document,
      SyntaxNode root,
      MemberDeclarationSyntax? declaration,
      SyntaxKind oldModifier,
      SyntaxKind newModifier)
   {
      if (ReferenceEquals(declaration, null))
         return Task.FromResult(document);

      var newModifierToken = SyntaxFactory.Token(newModifier);
      var indexOfOldModifier = declaration.Modifiers.IndexOf(oldModifier);

      MemberDeclarationSyntax newDeclaration;

      if (indexOfOldModifier >= 0)
      {
         var oldToken = declaration.Modifiers[indexOfOldModifier];
         newDeclaration = declaration.ReplaceToken(oldToken, newModifierToken);
      }
      else
      {
         var indexOfPartialKeyword = declaration.Modifiers.IndexOf(SyntaxKind.PartialKeyword);
         newDeclaration = indexOfPartialKeyword < 0 ? declaration.AddModifiers(newModifierToken) : declaration.WithModifiers(declaration.Modifiers.Insert(indexOfPartialKeyword, newModifierToken));
      }

      var newRoot = root.ReplaceNode(declaration, newDeclaration);
      var newDoc = document.WithSyntaxRoot(newRoot);

      return Task.FromResult(newDoc);
   }

   private static Task<Document> ChangeAccessibilityAsync(
      Document document,
      SyntaxNode root,
      AccessorDeclarationSyntax? declaration,
      SyntaxKind accessibility)
   {
      return ChangeAccessibilityAsync(document, root, declaration, declaration?.Modifiers ?? default, static (node, newModifiers) => node.WithModifiers(newModifiers), accessibility);
   }

   private static Task<Document> ChangeAccessibilityAsync(
      Document document,
      SyntaxNode root,
      MemberDeclarationSyntax? declaration,
      SyntaxKind accessibility)
   {
      return ChangeAccessibilityAsync(document, root, declaration, declaration?.Modifiers ?? default, static (node, newModifiers) => node.WithModifiers(newModifiers), accessibility);
   }

   private static Task<Document> ChangeAccessibilityAsync<T>(
      Document document,
      SyntaxNode root,
      T? declaration,
      SyntaxTokenList modifiers,
      Func<T, SyntaxTokenList, T> useNewModifiers,
      SyntaxKind accessibility)
      where T : CSharpSyntaxNode
   {
      if (ReferenceEquals(declaration, null))
         return Task.FromResult(document);

      var newAccessibilitySyntax = SyntaxFactory.Token(accessibility);
      var newModifiers = modifiers;
      var newDeclaration = declaration;

      if (modifiers.Count > 0)
      {
         var firstModifier = modifiers.FirstTokenOrDefault();
         var isFirstModiferRemoved = false;

         foreach (var currentModifier in newModifiers)
         {
            if (currentModifier.Kind() is SyntaxKind.PrivateKeyword or SyntaxKind.ProtectedKeyword or SyntaxKind.InternalKeyword or SyntaxKind.PublicKeyword && !currentModifier.IsKind(accessibility))
            {
               newModifiers = newModifiers.Remove(currentModifier);

               if (currentModifier == firstModifier)
                  isFirstModiferRemoved = true;
            }
         }

         if (!isFirstModiferRemoved && firstModifier.HasLeadingTrivia)
            newModifiers = newModifiers.RemoveAt(0).Insert(0, firstModifier.WithLeadingTrivia(SyntaxTriviaList.Empty));

         if (firstModifier.HasLeadingTrivia)
            newAccessibilitySyntax = newAccessibilitySyntax.WithLeadingTrivia(firstModifier.LeadingTrivia);

         if (firstModifier.HasTrailingTrivia)
            newAccessibilitySyntax = newAccessibilitySyntax.WithTrailingTrivia(firstModifier.TrailingTrivia);
      }
      else if (declaration.HasLeadingTrivia)
      {
         newAccessibilitySyntax = newAccessibilitySyntax.WithLeadingTrivia(declaration.GetLeadingTrivia())
                                                        .WithTrailingTrivia(SyntaxFactory.Whitespace(" "));
         newDeclaration = declaration.WithLeadingTrivia(SyntaxTriviaList.Empty);
      }

      newModifiers = newModifiers.Insert(0, newAccessibilitySyntax);

      newDeclaration = useNewModifiers(newDeclaration, newModifiers);
      var newRoot = root.ReplaceNode(declaration, newDeclaration);
      var newDoc = document.WithSyntaxRoot(newRoot);

      return Task.FromResult(newDoc);
   }

   private static Task<Document> RemovePropertySetterAsync(
      Document document,
      SyntaxNode root,
      PropertyDeclarationSyntax? declaration)
   {
      if (ReferenceEquals(declaration, null))
         return Task.FromResult(document);

      var setter = declaration.AccessorList?.Accessors.FirstNodeOrDefault(a => a.IsKind(SyntaxKind.SetAccessorDeclaration));

      if (!ReferenceEquals(setter, null))
      {
         var newAccessors = declaration.AccessorList!.Accessors.Remove(setter);
         var newAccessorList = declaration.AccessorList.WithAccessors(newAccessors);
         var newDeclaration = declaration.WithAccessorList(newAccessorList);
         var newRoot = root.ReplaceNode(declaration, newDeclaration);
         var newDoc = document.WithSyntaxRoot(newRoot);

         document = newDoc;
      }

      return Task.FromResult(document);
   }

   private static async Task<Document> AddKeyMemberEqualityComparerAttributeAsync(
      Document document,
      SyntaxNode root,
      TypeDeclarationSyntax? declaration,
      CancellationToken cancellationToken)
   {
      return await AddKeyMemberComparerAsync(
                document,
                root,
                declaration,
                "KeyMemberEqualityComparer",
                cancellationToken);
   }

   private static async Task<Document> AddKeyMemberComparerAttributeAsync(
      Document document,
      SyntaxNode root,
      TypeDeclarationSyntax? declaration,
      CancellationToken cancellationToken)
   {
      return await AddKeyMemberComparerAsync(
                document,
                root,
                declaration,
                "KeyMemberComparer",
                cancellationToken);
   }

   private static async Task<Document> AddKeyMemberComparerAsync(
      Document document,
      SyntaxNode root,
      TypeDeclarationSyntax? declaration,
      string comparerAttributeName,
      CancellationToken cancellationToken)
   {
      if (ReferenceEquals(declaration, null))
         return document;

      var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

      if (ReferenceEquals(model, null))
         return document;

      var valueObjectType = model.GetDeclaredSymbol(declaration, cancellationToken);

      if ((!valueObjectType.IsValueObjectType(out var keyedAttribute)
           || keyedAttribute.AttributeClass?.IsKeyedValueObjectAttribute() != true)
          && !valueObjectType.IsSmartEnum(out keyedAttribute))
      {
         return document;
      }

      var keyType = keyedAttribute.AttributeClass?.TypeArguments[0];

      if (ReferenceEquals(keyType, null))
         return document;

      var keyTypeName = keyType.ToMinimalDisplayString(model, declaration.GetLocation().SourceSpan.Start);

      var accessorTypeName = keyType.SpecialType == SpecialType.System_String
                                ? $"global::{Constants.Attributes.NAMESPACE}.ComparerAccessors.StringOrdinalIgnoreCase"
                                : $"global::{Constants.Attributes.NAMESPACE}.ComparerAccessors.Default<{keyTypeName}>";

      // The names are fully qualified so the fix compiles in documents without 'using Thinktecture;'.
      // The simplifier reduces them back to the short form when the namespace is imported.
      var comparerAttributeType = SyntaxFactory.ParseName($"global::{Constants.Attributes.NAMESPACE}.{comparerAttributeName}<{accessorTypeName}, {keyTypeName}>")
                                               .WithAdditionalAnnotations(Simplifier.Annotation);
      var comparerAttribute = SyntaxFactory.Attribute(comparerAttributeType);

      var newDeclaration = declaration.AddAttributeLists(SyntaxFactory.AttributeList([comparerAttribute]));
      var newRoot = root.ReplaceNode(declaration, newDeclaration);
      var newDoc = document.WithSyntaxRoot(newRoot);

      return newDoc;
   }

   private static async Task<Document> AddDefaultStringComparisonAsync(
      Document document,
      SyntaxNode root,
      TypeDeclarationSyntax? declaration,
      CancellationToken cancellationToken)
   {
      if (ReferenceEquals(declaration, null))
         return document;

      var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

      if (ReferenceEquals(model, null))
         return document;

      var valueObjectType = model.GetDeclaredSymbol(declaration, cancellationToken);

      if (!valueObjectType.IsValueObjectType(out var valueObjectAttribute)
          || ReferenceEquals(valueObjectAttribute.ApplicationSyntaxReference, null)
          || valueObjectAttribute.AttributeClass?.IsComplexValueObjectAttribute() != true)
      {
         return document;
      }

      var attributeSyntax = await valueObjectAttribute.ApplicationSyntaxReference.GetSyntaxAsync(cancellationToken) as AttributeSyntax;

      if (ReferenceEquals(attributeSyntax, null))
      {
         return document;
      }

      var newAttribute = attributeSyntax.AddArgumentListArguments(
         SyntaxFactory.AttributeArgument(SyntaxFactory.ParseExpression("global::System.StringComparison.OrdinalIgnoreCase").WithAdditionalAnnotations(Simplifier.Annotation))
                      .WithNameEquals(SyntaxFactory.NameEquals("DefaultStringComparison")));

      var newDeclaration = declaration.ReplaceNode(attributeSyntax, newAttribute);
      var newRoot = root.ReplaceNode(declaration, newDeclaration);
      var newDoc = document.WithSyntaxRoot(newRoot);

      return newDoc;
   }

   private static async Task<Document> GenerateValidateMethodAsync(
      Document document,
      SyntaxNode root,
      TypeDeclarationSyntax? declaration,
      CancellationToken cancellationToken)
   {
      if (ReferenceEquals(declaration, null))
         return document;

      var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

      if (ReferenceEquals(model, null))
         return document;

      var objectType = model.GetDeclaredSymbol(declaration, cancellationToken);

      if (ReferenceEquals(objectType, null))
         return document;

      var validationErrorType = objectType.FindAttribute(static attr => attr.IsValidationErrorAttribute())?.AttributeClass?.TypeArguments[0];
      var newDeclaration = declaration;

      var attributes = objectType.GetAttributes();

      for (var i = 0; i < attributes.Length; i++)
      {
         var attribute = attributes[i];

         if (attribute.AttributeClass?.IsObjectFactoryAttribute() != true)
            continue;

         var valueType = attribute.AttributeClass.TypeArguments[0];

         if (objectType.HasValidateMethod(valueType, validationErrorType))
            continue;

         var objectTypeName = SyntaxFactory.ParseTypeName(objectType.ToMinimalDisplayString(model, declaration.GetLocation().SourceSpan.Start));
         var valueTypeName = SyntaxFactory.ParseTypeName(valueType.WithNullableAnnotation(NullableAnnotation.Annotated).ToMinimalDisplayString(model, declaration.GetLocation().SourceSpan.Start));
         var validationErrorTypeName = ReferenceEquals(validationErrorType, null)
                                          ? SyntaxFactory.ParseTypeName($"global::{Constants.ValidationError.FULL_NAME}").WithAdditionalAnnotations(Simplifier.Annotation)
                                          : SyntaxFactory.ParseTypeName(validationErrorType.ToMinimalDisplayString(model, declaration.GetLocation().SourceSpan.Start));

         var valueParameter = SyntaxFactory.Parameter(SyntaxFactory.Identifier("value"))
                                           .WithType(valueTypeName);

         var providerParameter = SyntaxFactory.Parameter(SyntaxFactory.Identifier("provider"))
                                              .WithType(SyntaxFactory.NullableType(SyntaxFactory.ParseTypeName("global::System.IFormatProvider").WithAdditionalAnnotations(Simplifier.Annotation)));

         var itemOutType = objectType.IsReferenceType
                              ? SyntaxFactory.NullableType(objectTypeName)
                              : objectTypeName;

         var itemParameter = SyntaxFactory.Parameter(SyntaxFactory.Identifier("item"))
                                          .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.OutKeyword)))
                                          .WithType(itemOutType);

         var returnType = SyntaxFactory.NullableType(validationErrorTypeName);

         var methodBody = SyntaxFactory.Block(BuildThrowNotImplementedException());

         var validateMethod = SyntaxFactory.MethodDeclaration(returnType, Constants.Methods.VALIDATE)
                                           .WithModifiers(SyntaxFactory.TokenList(
                                                             SyntaxFactory.Token(SyntaxKind.PublicKeyword),
                                                             SyntaxFactory.Token(SyntaxKind.StaticKeyword)))
                                           .WithParameterList(SyntaxFactory.ParameterList(
                                                                 SyntaxFactory.SeparatedList([valueParameter, providerParameter, itemParameter])))
                                           .WithBody(methodBody)
                                           .WithLeadingTrivia(SyntaxFactory.CarriageReturnLineFeed);

         newDeclaration = newDeclaration.AddMembers(validateMethod);
      }

      var newRoot = root.ReplaceNode(declaration, newDeclaration);
      var newDoc = document.WithSyntaxRoot(newRoot);

      return newDoc;
   }

   private static async Task<Document> GenerateToValueMethodAsync(
      Document document,
      SyntaxNode root,
      TypeDeclarationSyntax? declaration,
      CancellationToken cancellationToken)
   {
      if (ReferenceEquals(declaration, null))
         return document;

      var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

      if (ReferenceEquals(model, null))
         return document;

      var objectType = model.GetDeclaredSymbol(declaration, cancellationToken);

      if (ReferenceEquals(objectType, null))
         return document;

      var attributes = objectType.GetAttributes();
      var newDeclaration = declaration;

      for (var i = 0; i < attributes.Length; i++)
      {
         var attribute = attributes[i];

         if (attribute.AttributeClass?.IsObjectFactoryAttribute() != true)
            continue;

         var valueType = attribute.AttributeClass.TypeArguments[0];

         if (!attribute.NeedsToValueMethod() || objectType.HasToValueMethod(valueType))
            continue;

         var valueTypeName = SyntaxFactory.ParseTypeName(valueType.ToMinimalDisplayString(model, declaration.GetLocation().SourceSpan.Start));

         var methodBody = SyntaxFactory.Block(BuildThrowNotImplementedException());

         var toValueMethod = SyntaxFactory.MethodDeclaration(valueTypeName, Constants.Methods.TO_VALUE)
                                          .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword)))
                                          .WithParameterList(SyntaxFactory.ParameterList())
                                          .WithBody(methodBody)
                                          .WithLeadingTrivia(SyntaxFactory.CarriageReturnLineFeed);

         newDeclaration = newDeclaration.AddMembers(toValueMethod);
      }

      var newRoot = root.ReplaceNode(declaration, newDeclaration);
      var newDoc = document.WithSyntaxRoot(newRoot);

      return newDoc;
   }

   private static ThrowStatementSyntax BuildThrowNotImplementedException()
   {
      var notImplementedExceptionType = SyntaxFactory.ParseTypeName($"global::System.{nameof(NotImplementedException)}").WithAdditionalAnnotations(Simplifier.Annotation);
      var newNotImplementedException = SyntaxFactory.ObjectCreationExpression(notImplementedExceptionType, SyntaxFactory.ArgumentList(), null);
      var throwStatement = SyntaxFactory.ThrowStatement(newNotImplementedException);
      return throwStatement;
   }

   private static async Task<Document> AlignComparisonEqualityOperatorsAsync(
      Document document,
      SyntaxNode root,
      TypeDeclarationSyntax? declaration,
      CancellationToken cancellationToken)
   {
      if (ReferenceEquals(declaration, null))
         return document;

      var model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

      if (ReferenceEquals(model, null))
         return document;

      var type = model.GetDeclaredSymbol(declaration, cancellationToken);

      // Find SmartEnum or ValueObject attribute
      AttributeData? targetAttributeData = null;

      if (type.IsSmartEnum(out var smartEnumAttribute))
      {
         targetAttributeData = smartEnumAttribute;
      }
      else if (type.IsKeyedValueObjectType(out var valueObjectAttribute))
      {
         targetAttributeData = valueObjectAttribute;
      }

      if (ReferenceEquals(targetAttributeData?.ApplicationSyntaxReference, null))
         return document;

      var attributeSyntax = await targetAttributeData.ApplicationSyntaxReference.GetSyntaxAsync(cancellationToken) as AttributeSyntax;

      if (ReferenceEquals(attributeSyntax, null))
         return document;

      var argumentList = attributeSyntax.ArgumentList;
      AttributeArgumentSyntax? comparisonArg = null;
      AttributeArgumentSyntax? equalityArg = null;

      if (!ReferenceEquals(argumentList, null))
      {
         for (var i = 0; i < argumentList.Arguments.Count; i++)
         {
            var arg = argumentList.Arguments[i];
            var name = arg.NameEquals?.Name.Identifier.Text;

            switch (name)
            {
               case Constants.Attributes.Properties.COMPARISON_OPERATORS:
                  comparisonArg = arg;
                  break;
               case Constants.Attributes.Properties.EQUALITY_COMPARISON_OPERATORS:
                  equalityArg = arg;
                  break;
            }
         }
      }

      var comparisonValue = GetOperatorsGenerationValue(model, comparisonArg?.Expression, cancellationToken);
      var equalityValue = GetOperatorsGenerationValue(model, equalityArg?.Expression, cancellationToken);

      if (comparisonValue == equalityValue)
         return document;

      var newOperatorsGeneration = (comparisonValue, equalityValue) switch
      {
         (null, not null) => equalityValue,
         (not null, null) => comparisonValue,
         (not null, not null) => comparisonValue is OperatorsGeneration.None || equalityValue is OperatorsGeneration.None
                                    ? OperatorsGeneration.None
                                    : comparisonValue.Value > equalityValue.Value ? comparisonValue : equalityValue,
         (_, _) => OperatorsGeneration.None
      };

      var newArgumentList = argumentList ?? SyntaxFactory.AttributeArgumentList();

      if (comparisonValue != newOperatorsGeneration)
      {
         var newArg = SyntaxFactory.AttributeArgument(SyntaxFactory.ParseExpression($"global::{Constants.Attributes.NAMESPACE}.OperatorsGeneration.{newOperatorsGeneration.ToString()}").WithAdditionalAnnotations(Simplifier.Annotation))
                                   .WithNameEquals(SyntaxFactory.NameEquals(SyntaxFactory.IdentifierName(Constants.Attributes.Properties.COMPARISON_OPERATORS)));

         newArgumentList = ReferenceEquals(comparisonArg, null)
                              ? newArgumentList.WithArguments(newArgumentList.Arguments.Add(newArg))
                              : newArgumentList.ReplaceNode(comparisonArg, newArg);
      }

      if (equalityValue != newOperatorsGeneration)
      {
         var newArg = SyntaxFactory.AttributeArgument(SyntaxFactory.ParseExpression($"global::{Constants.Attributes.NAMESPACE}.OperatorsGeneration.{newOperatorsGeneration.ToString()}").WithAdditionalAnnotations(Simplifier.Annotation))
                                   .WithNameEquals(SyntaxFactory.NameEquals(SyntaxFactory.IdentifierName(Constants.Attributes.Properties.EQUALITY_COMPARISON_OPERATORS)));

         newArgumentList = ReferenceEquals(equalityArg, null)
                              ? newArgumentList.WithArguments(newArgumentList.Arguments.Add(newArg))
                              : newArgumentList.ReplaceNode(equalityArg, newArg);
      }

      var newAttribute = attributeSyntax.WithArgumentList(newArgumentList);
      var newDeclaration = declaration.ReplaceNode(attributeSyntax, newAttribute);
      var newRoot = root.ReplaceNode(declaration, newDeclaration);
      return document.WithSyntaxRoot(newRoot);
   }

   // Helper that tries to resolve the enum value of an expression referencing OperatorsGeneration.
   private static OperatorsGeneration? GetOperatorsGenerationValue(SemanticModel model, ExpressionSyntax? expr, CancellationToken cancellationToken)
   {
      if (ReferenceEquals(expr, null))
         return null;

      // Try constant value first.
      var constant = model.GetConstantValue(expr, cancellationToken);

      if (constant.HasValue)
      {
         switch (constant.Value)
         {
            case int i when Enum.IsDefined(typeof(OperatorsGeneration), i):
               return (OperatorsGeneration)i;
            case OperatorsGeneration og:
               return og;
         }
      }

      // Try symbol info (enum field access or qualified name)
      var symbol = model.GetSymbolInfo(expr, cancellationToken).Symbol;

      if (symbol is IFieldSymbol { ContainingType: { TypeKind: TypeKind.Enum, Name: nameof(OperatorsGeneration) } } field)
      {
         if (Enum.TryParse(field.Name, out OperatorsGeneration parsed))
            return parsed;
      }

      return null;
   }

   private static Task<Document> MakeAllLambdasStaticAsync(
      Document document,
      SyntaxNode root,
      InvocationExpressionSyntax invocation)
   {
      var lambdas = invocation.ArgumentList.Arguments
                              .Select(a => a.Expression)
                              .OfType<LambdaExpressionSyntax>()
                              .Where(l => !l.Modifiers.Any(SyntaxKind.StaticKeyword))
                              .ToList();

      var newRoot = root.ReplaceNodes(lambdas, (original, _) =>
      {
         var staticToken = SyntaxFactory.Token(SyntaxKind.StaticKeyword).WithTrailingTrivia(SyntaxFactory.Space);
         return original.WithModifiers(original.Modifiers.Insert(0, staticToken));
      });

      return Task.FromResult(document.WithSyntaxRoot(newRoot));
   }

   private static bool TryGetCapturedVariables(
      SemanticModel semanticModel,
      InvocationExpressionSyntax invocation,
      out List<ISymbol> captures)
   {
      captures = [];
      var seenSymbols = new HashSet<ISymbol>(SymbolEqualityComparer.Default);

      foreach (var argument in invocation.ArgumentList.Arguments)
      {
         if (argument.Expression is not LambdaExpressionSyntax lambda)
            continue;

         if (lambda.Modifiers.Any(SyntaxKind.StaticKeyword))
            continue;

         var lambdaBody = (SyntaxNode?)lambda.ExpressionBody ?? lambda.Block;

         if (ReferenceEquals(lambdaBody, null))
            continue;

         var dataFlow = semanticModel.AnalyzeDataFlow(lambdaBody);

         if (!dataFlow.Succeeded)
            return false;

         var lambdaParams = GetLambdaParameterSymbols(semanticModel, lambda);

         foreach (var symbol in dataFlow.DataFlowsIn)
         {
            if (lambdaParams.Contains(symbol, SymbolEqualityComparer.Default))
               continue;

            switch (symbol)
            {
               // "this" capture: the lambda references instance members implicitly (e.g., Foo() instead of this.Foo()).
               // The identifier-replacement logic below can't reliably rewrite implicit "this" references to "state",
               // so we bail out of the state-overload refactoring for now.
               case IParameterSymbol { IsThis: true }:
               // Ref locals/parameters can't be packaged into a state tuple — copying would lose reference semantics.
               case IParameterSymbol { RefKind: not RefKind.None }:
               case ILocalSymbol { RefKind: not RefKind.None }:
                  return false;
            }

            if (seenSymbols.Add(symbol))
               captures.Add(symbol);
         }

         // An outer variable that the lambda writes to cannot be supported: adding 'static' does not compile,
         // and the state overload copies the value into the state argument, so the assignment would not reach
         // the original variable. Write-only captures are not part of DataFlowsIn, so check WrittenInside.
         foreach (var symbol in dataFlow.WrittenInside)
         {
            if (lambdaParams.Contains(symbol, SymbolEqualityComparer.Default))
               continue;

            if (dataFlow.VariablesDeclared.Contains(symbol, SymbolEqualityComparer.Default))
               continue;

            return false;
         }
      }

      return true;
   }

   private static ImmutableArray<ISymbol> GetLambdaParameterSymbols(
      SemanticModel semanticModel,
      LambdaExpressionSyntax lambda)
   {
      if (lambda is SimpleLambdaExpressionSyntax simple)
      {
         return semanticModel.GetDeclaredSymbol(simple.Parameter) is { } symbol
                   ? [symbol]
                   : [];
      }

      if (lambda is ParenthesizedLambdaExpressionSyntax paren)
      {
         var builder = ImmutableArray.CreateBuilder<ISymbol>();

         foreach (var param in paren.ParameterList.Parameters)
         {
            if (semanticModel.GetDeclaredSymbol(param) is { } symbol)
               builder.Add(symbol);
         }

         return builder.ToImmutable();
      }

      return [];
   }

   private static async Task<Document> UseStateOverloadAsync(
      Document document,
      InvocationExpressionSyntax invocation,
      List<ISymbol> captures,
      CancellationToken cancellationToken)
   {
      var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

      if (ReferenceEquals(root, null))
         return document;

      var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

      if (ReferenceEquals(semanticModel, null))
         return document;

      // Resolve the actual state parameter name from the state overload sibling method
      var stateParameterName = Constants.Parameters.STATE;

      if (semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is IMethodSymbol currentMethod)
      {
         var containingType = currentMethod.ContainingType;
         var methodName = currentMethod.Name;

         foreach (var member in containingType.GetMembers(methodName))
         {
            if (member is IMethodSymbol sibling
                && sibling.OriginalDefinition.Parameters.Length > 0
                && sibling.OriginalDefinition.Parameters[0].Type.TypeKind == TypeKind.TypeParameter)
            {
               stateParameterName = sibling.Parameters[0].Name;
               break;
            }
         }
      }

      // Build state expression
      ExpressionSyntax stateExpression;

      if (captures.Count == 1)
      {
         stateExpression = SyntaxFactory.IdentifierName(captures[0].Name);
      }
      else
      {
         var tupleElements = captures.Select(c =>
                                                SyntaxFactory.Argument(SyntaxFactory.IdentifierName(c.Name)));

         stateExpression = SyntaxFactory.TupleExpression(
            SyntaxFactory.SeparatedList(tupleElements));
      }

      // Build new arguments
      var newArguments = new List<ArgumentSyntax>();

      // State argument (first)
      var stateArg = SyntaxFactory.Argument(
         SyntaxFactory.NameColon(stateParameterName),
         default,
         stateExpression);
      newArguments.Add(stateArg);

      var captureSet = new HashSet<ISymbol>(captures, SymbolEqualityComparer.Default);

      // Transform each existing argument
      foreach (var argument in invocation.ArgumentList.Arguments)
      {
         if (argument.Expression is LambdaExpressionSyntax lambda
             && !lambda.Modifiers.Any(SyntaxKind.StaticKeyword))
         {
            var newLambda = TransformLambdaForStateOverload(semanticModel, lambda, captures, captureSet, stateParameterName);
            newArguments.Add(argument.WithExpression(newLambda));
         }
         else
         {
            newArguments.Add(argument);
         }
      }

      var newArgumentList = invocation.ArgumentList.WithArguments(
         SyntaxFactory.SeparatedList(newArguments));

      var newInvocation = invocation.WithArgumentList(newArgumentList);
      var newRoot = root.ReplaceNode(invocation, newInvocation);

      return document.WithSyntaxRoot(newRoot);
   }

   private static LambdaExpressionSyntax TransformLambdaForStateOverload(
      SemanticModel semanticModel,
      LambdaExpressionSyntax lambda,
      List<ISymbol> captures,
      HashSet<ISymbol> captureSet,
      string stateParameterName)
   {
      // Step 1: Replace capture references in the body
      var body = (SyntaxNode?)lambda.ExpressionBody ?? lambda.Block;

      if (ReferenceEquals(body, null))
         return lambda;

      var identifiersToReplace = new Dictionary<IdentifierNameSyntax, ExpressionSyntax>();

      foreach (var identifier in body.DescendantNodes().OfType<IdentifierNameSyntax>())
      {
         var symbolInfo = semanticModel.GetSymbolInfo(identifier);

         if (ReferenceEquals(symbolInfo.Symbol, null) || !captureSet.Contains(symbolInfo.Symbol))
            continue;

         ExpressionSyntax replacement;

         if (captures.Count == 1)
         {
            replacement = SyntaxFactory.IdentifierName(stateParameterName).WithTriviaFrom(identifier);
         }
         else
         {
            replacement = SyntaxFactory.MemberAccessExpression(
               SyntaxKind.SimpleMemberAccessExpression,
               SyntaxFactory.IdentifierName(stateParameterName),
               SyntaxFactory.IdentifierName(identifier.Identifier.Text)).WithTriviaFrom(identifier);
         }

         identifiersToReplace[identifier] = replacement;
      }

      // Apply body replacements
      var transformedLambda = identifiersToReplace.Count > 0
                                 ? lambda.ReplaceNodes(identifiersToReplace.Keys, (original, _) => identifiersToReplace[original])
                                 : lambda;

      // Step 2: Add static modifier
      var newModifiers = transformedLambda.Modifiers;

      if (!newModifiers.Any(SyntaxKind.StaticKeyword))
      {
         var staticToken = SyntaxFactory.Token(SyntaxKind.StaticKeyword).WithTrailingTrivia(SyntaxFactory.Space);
         newModifiers = newModifiers.Insert(0, staticToken);
      }

      // Step 3: Add state parameter
      var stateParam = SyntaxFactory.Parameter(SyntaxFactory.Identifier(stateParameterName));

      if (transformedLambda is SimpleLambdaExpressionSyntax simple)
      {
         var paramList = SyntaxFactory.ParameterList(
            SyntaxFactory.SeparatedList([stateParam, simple.Parameter]));

         return SyntaxFactory.ParenthesizedLambdaExpression()
                             .WithModifiers(newModifiers)
                             .WithParameterList(paramList)
                             .WithArrowToken(simple.ArrowToken)
                             .WithExpressionBody(simple.ExpressionBody)
                             .WithBlock(simple.Block)
                             .WithTriviaFrom(transformedLambda);
      }

      if (transformedLambda is ParenthesizedLambdaExpressionSyntax paren)
      {
         var allParams = paren.ParameterList.Parameters.Insert(0, stateParam);

         if (allParams.Count == 1)
         {
            // Single parameter — use SimpleLambdaExpressionSyntax: state => ...
            return SyntaxFactory.SimpleLambdaExpression(stateParam)
                                .WithModifiers(newModifiers)
                                .WithArrowToken(paren.ArrowToken)
                                .WithExpressionBody(paren.ExpressionBody)
                                .WithBlock(paren.Block)
                                .WithTriviaFrom(transformedLambda);
         }

         var newParamList = paren.ParameterList.WithParameters(allParams);
         return paren.WithModifiers(newModifiers).WithParameterList(newParamList);
      }

      return transformedLambda;
   }

   private static Task<Document> AddNotnullConstraintAsync(
      Document document,
      SyntaxNode root,
      TypeDeclarationSyntax? typeDeclaration,
      string typeParamName)
   {
      if (ReferenceEquals(typeDeclaration, null))
         return Task.FromResult(document);

      var notnullConstraint = SyntaxFactory.TypeConstraint(SyntaxFactory.IdentifierName("notnull"));

      var existingClause = typeDeclaration.ConstraintClauses
         .FirstOrDefault(c => c.Name.Identifier.Text == typeParamName);

      TypeDeclarationSyntax newTypeDeclaration;

      if (!ReferenceEquals(existingClause, null))
      {
         var newConstraints = existingClause.Constraints.Insert(0, notnullConstraint);
         var newClause = existingClause.WithConstraints(newConstraints);
         newTypeDeclaration = typeDeclaration.ReplaceNode(existingClause, newClause);
      }
      else
      {
         var constraintClause = SyntaxFactory.TypeParameterConstraintClause(
               SyntaxFactory.IdentifierName(typeParamName))
            .WithConstraints(SyntaxFactory.SingletonSeparatedList<TypeParameterConstraintSyntax>(notnullConstraint))
            .WithWhereKeyword(SyntaxFactory.Token(SyntaxKind.WhereKeyword).WithTrailingTrivia(SyntaxFactory.Space))
            .WithColonToken(SyntaxFactory.Token(SyntaxKind.ColonToken).WithTrailingTrivia(SyntaxFactory.Space));

         newTypeDeclaration = typeDeclaration.AddConstraintClauses(constraintClause);
      }

      var newRoot = root.ReplaceNode(typeDeclaration, newTypeDeclaration);

      return Task.FromResult(document.WithSyntaxRoot(newRoot));
   }

   private sealed class CodeFixesContext(Diagnostic diagnostic, SyntaxNode root)
   {
      public TypeDeclarationSyntax? TypeDeclaration => field ??= GetDeclaration<TypeDeclarationSyntax>();
      public FieldDeclarationSyntax? FieldDeclaration => field ??= GetDeclaration<FieldDeclarationSyntax>();
      public MemberDeclarationSyntax? MemberDeclaration => field ??= GetDeclaration<MemberDeclarationSyntax>();
      public PropertyDeclarationSyntax? PropertyDeclaration => field ??= GetDeclaration<PropertyDeclarationSyntax>();
      public MethodDeclarationSyntax? MethodDeclaration => field ??= GetDeclaration<MethodDeclarationSyntax>();
      public InvocationExpressionSyntax? InvocationExpressionSyntax => field ??= GetDeclaration<InvocationExpressionSyntax>();

      private T? GetDeclaration<T>()
         where T : CSharpSyntaxNode
      {
         var diagnosticSpan = diagnostic.Location.SourceSpan;
         return root.FindToken(diagnosticSpan.Start).Parent?.AncestorsAndSelf().OfType<T>().FirstOrDefault();
      }
   }
}
