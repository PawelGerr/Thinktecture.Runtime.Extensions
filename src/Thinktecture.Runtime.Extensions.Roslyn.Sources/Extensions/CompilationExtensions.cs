using Microsoft.CodeAnalysis.CSharp;
using Thinktecture.CodeAnalysis;

namespace Thinktecture;

public static class CompilationExtensions
{
   // The value of 'LanguageVersion.CSharp15'. Roslyn 5.0.0 has no member for it.
   private const int _CSHARP_15 = 1500;

   /// <summary>
   /// Returns <c>true</c> when the compiler accepts the modifier <c>closed</c> (C# 15) in this compilation.
   /// </summary>
   public static bool SupportsClosedTypes(this Compilation compilation)
   {
      return SupportsFeature(compilation, Constants.Keywords.CLOSED, Constants.CompilerSupportTypes.IS_CLOSED_TYPE_ATTRIBUTE);
   }

   /// <summary>
   /// Returns <c>true</c> when the compiler accepts C# 15 union types in this compilation,
   /// i.e. when it treats a type with the attribute <c>System.Runtime.CompilerServices.UnionAttribute</c> as a union.
   /// </summary>
   public static bool SupportsUnionTypes(this Compilation compilation)
   {
      return SupportsFeature(compilation, Constants.Keywords.UNION, Constants.CompilerSupportTypes.UNION_ATTRIBUTE);
   }

   private static bool SupportsFeature(Compilation compilation, string keyword, string attributeMetadataName)
   {
      if (compilation is not CSharpCompilation csharpCompilation || (int)csharpCompilation.LanguageVersion < _CSHARP_15)
         return false;

      // 'Preview' passes the version check with every compiler, so ask the compiler whether it knows the keyword.
      if (SyntaxFacts.GetContextualKeywordKind(keyword) == SyntaxKind.None)
         return false;

      // The compiler needs the attribute and its parameterless constructor (CS0656 otherwise).
      var attribute = compilation.GetTypeByMetadataName(attributeMetadataName);

      if (ReferenceEquals(attribute, null) || !compilation.IsSymbolAccessibleWithin(attribute, compilation.Assembly))
         return false;

      for (var i = 0; i < attribute.InstanceConstructors.Length; i++)
      {
         var ctor = attribute.InstanceConstructors[i];

         if (ctor.Parameters.IsEmpty && compilation.IsSymbolAccessibleWithin(ctor, compilation.Assembly))
            return true;
      }

      return false;
   }
}
