using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Thinktecture.CodeAnalysis;

namespace Thinktecture;

public static class AttributeSyntaxExtensions
{
   /// <summary>
   /// Returns the attribute with the named argument <c>SkipCSharpUnion = true</c>.
   /// An existing argument <c>SkipCSharpUnion</c> gets the value <c>true</c>, otherwise the argument is appended as the last argument.
   /// The method changes only the syntax of the argument list and keeps the trivia of the existing arguments.
   /// </summary>
   public static AttributeSyntax WithSkipCSharpUnion(this AttributeSyntax attribute)
   {
      var newArgumentList = SyntaxFactory.ParseAttributeArgumentList($"({Constants.Attributes.Properties.SKIP_CSHARP_UNION} = true)")!;
      var argumentList = attribute.ArgumentList;

      if (ReferenceEquals(argumentList, null))
         return attribute.WithArgumentList(newArgumentList);

      var arguments = argumentList.Arguments;

      for (var i = 0; i < arguments.Count; i++)
      {
         var argument = arguments[i];

         if (argument.NameEquals?.Name.Identifier.ValueText != Constants.Attributes.Properties.SKIP_CSHARP_UNION)
            continue;

         var trueLiteral = SyntaxFactory.LiteralExpression(SyntaxKind.TrueLiteralExpression).WithTriviaFrom(argument.Expression);

         return attribute.WithArgumentList(argumentList.WithArguments(arguments.Replace(argument, argument.WithExpression(trueLiteral))));
      }

      var newArgument = newArgumentList.Arguments[0];

      if (arguments.Count == 0)
         return attribute.WithArgumentList(argumentList.WithArguments(SyntaxFactory.SingletonSeparatedList(newArgument)));

      // The new argument takes the trailing trivia of the former last argument, so that a line break before ')' stays in place.
      var lastArgument = arguments[arguments.Count - 1];
      var nodesAndTokens = arguments.GetWithSeparators()
                                    .Replace(lastArgument, lastArgument.WithoutTrailingTrivia())
                                    .Add(SyntaxFactory.Token(SyntaxKind.CommaToken).WithTrailingTrivia(SyntaxFactory.Space))
                                    .Add(newArgument.WithTrailingTrivia(lastArgument.GetTrailingTrivia()));

      return attribute.WithArgumentList(argumentList.WithArguments(SyntaxFactory.SeparatedList<AttributeArgumentSyntax>(nodesAndTokens)));
   }
}
