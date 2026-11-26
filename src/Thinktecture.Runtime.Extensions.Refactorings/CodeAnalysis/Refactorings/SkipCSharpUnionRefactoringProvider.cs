using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Thinktecture.CodeAnalysis.Refactorings;

/// <summary>
/// Offers "Set 'SkipCSharpUnion = true'" on the attribute of an ad hoc union and on the type identifier of the declaration
/// that carries this attribute. The action is offered for a candidate that is no C# union: the setting is not <c>true</c>,
/// the compilation supports C# 15 union types, and the type carries no <c>System.Runtime.CompilerServices.UnionAttribute</c>.
/// The generator emits this attribute exactly when the union has no obstacle, so the action remains for a union with TTRESG086.
/// A compilation without generated code offers the action for every candidate.
/// </summary>
[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = nameof(SkipCSharpUnionRefactoringProvider))]
public sealed class SkipCSharpUnionRefactoringProvider : CodeRefactoringProvider
{
   private const string _TITLE = "Set 'SkipCSharpUnion = true'";

   public override async Task ComputeRefactoringsAsync(CodeRefactoringContext context)
   {
      var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

      if (ReferenceEquals(root, null))
         return;

      var node = root.FindNode(context.Span);
      var attributeSyntax = node.AncestorsAndSelf().OfType<AttributeSyntax>().FirstOrDefault();
      TypeDeclarationSyntax? typeDeclaration;

      if (!ReferenceEquals(attributeSyntax, null))
      {
         // Case 1: the span is inside an attribute of a type declaration.
         typeDeclaration = attributeSyntax.Parent?.Parent as TypeDeclarationSyntax;
      }
      else
      {
         // Case 2: the span is inside the identifier of a type declaration.
         typeDeclaration = node.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().FirstOrDefault();

         if (ReferenceEquals(typeDeclaration, null) || !typeDeclaration.Identifier.Span.Contains(context.Span))
            return;
      }

      if (ReferenceEquals(typeDeclaration, null))
         return;

      // Both cases need an ad hoc union attribute that is written on this declaration.
      // A declaration without an attribute list has none, so the semantic model is not requested for it.
      if (typeDeclaration.AttributeLists.Count == 0)
         return;

      var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

      if (ReferenceEquals(semanticModel, null)
          || semanticModel.GetDeclaredSymbol(typeDeclaration, context.CancellationToken) is not { } type
          || !semanticModel.Compilation.SupportsUnionTypes())
         return;

      AttributeData? adHocUnionAttribute = null;
      var attributes = type.GetAttributes();

      for (var i = 0; i < attributes.Length; i++)
      {
         var attribute = attributes[i];

         // The type is a C# union already, through a written attribute or through the generated one.
         if (attribute.AttributeClass.IsCompilerUnionAttribute())
            return;

         if (!attribute.AttributeClass.IsAdHocUnionAttribute())
            continue;

         var syntaxReference = attribute.ApplicationSyntaxReference;

         if (ReferenceEquals(syntaxReference, null) || syntaxReference.SyntaxTree != typeDeclaration.SyntaxTree)
            continue;

         // Case 1 needs the attribute under the caret, case 2 an ad hoc union attribute of this declaration.
         var isMatch = ReferenceEquals(attributeSyntax, null)
                          ? typeDeclaration.Span.Contains(syntaxReference.Span)
                          : syntaxReference.Span == attributeSyntax.Span;

         if (isMatch)
            adHocUnionAttribute = attribute;
      }

      if (ReferenceEquals(adHocUnionAttribute, null) || adHocUnionAttribute.FindSkipCSharpUnion() == true)
         return;

      // The attribute is taken from the root of the document, because the action replaces it in this root.
      var adHocUnionAttributeSyntax = root.FindNode(adHocUnionAttribute.ApplicationSyntaxReference!.Span).AncestorsAndSelf().OfType<AttributeSyntax>().FirstOrDefault();

      if (ReferenceEquals(adHocUnionAttributeSyntax, null))
         return;

      context.RegisterRefactoring(
         CodeAction.Create(
            title: _TITLE,
            createChangedDocument: _ => SetSkipCSharpUnionAsync(context.Document, root, adHocUnionAttributeSyntax),
            equivalenceKey: _TITLE));
   }

   private static Task<Document> SetSkipCSharpUnionAsync(
      Document document,
      SyntaxNode root,
      AttributeSyntax adHocUnionAttribute)
   {
      var newRoot = root.ReplaceNode(adHocUnionAttribute, adHocUnionAttribute.WithSkipCSharpUnion());

      return Task.FromResult(document.WithSyntaxRoot(newRoot));
   }
}
