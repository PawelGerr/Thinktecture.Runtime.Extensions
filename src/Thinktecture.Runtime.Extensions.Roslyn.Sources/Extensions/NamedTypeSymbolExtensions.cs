using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Thinktecture.CodeAnalysis;
using Thinktecture.CodeAnalysis.SmartEnums;

namespace Thinktecture;

public static class NamedTypeSymbolExtensions
{
   public static BaseTypeState? GetBaseType(
      this INamedTypeSymbol type,
      TypedMemberStateFactory factory)
   {
      if (type.BaseType.IsNullOrDotnetBaseType() || type.BaseType.Kind == SymbolKind.ErrorType)
         return null;

      var constructors = type.BaseType.GetAccessibleConstructors(type, factory);
      return new BaseTypeState(constructors);
   }

#pragma warning disable CA1859
   private static ImmutableArray<ConstructorState> GetAccessibleConstructors(
      this INamedTypeSymbol type,
      INamedTypeSymbol derivedType,
      TypedMemberStateFactory factory)
#pragma warning restore CA1859
   {
      if (type.Constructors.IsDefaultOrEmpty)
         return [];

      var isSameAssembly = SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, derivedType.ContainingAssembly);

      bool? isNestedInside = null;
      bool GetIsNestedInside() => isNestedInside ??= derivedType.IsNestedInside(type);

      bool? hasInternalsVisibleTo = null;
      bool GetHasInternalsVisibleTo() => hasInternalsVisibleTo ??= type.ContainingAssembly.HasInternalsVisibleToFor(derivedType.ContainingAssembly);

      ImmutableArray<ConstructorState>.Builder? ctorStates = null;

      for (var i = 0; i < type.Constructors.Length; i++)
      {
         var ctor = type.Constructors[i];

         if (ctor.DeclaredAccessibility is Accessibility.Protected or Accessibility.Public or Accessibility.ProtectedOrInternal // always accessible
             || (ctor.DeclaredAccessibility == Accessibility.Internal && (isSameAssembly || GetHasInternalsVisibleTo()))
             || (ctor.DeclaredAccessibility == Accessibility.ProtectedAndInternal && isSameAssembly) // private protected: only same assembly, IVT does NOT apply
             || (ctor.DeclaredAccessibility == Accessibility.Private && GetIsNestedInside())         // private but derived type is nested inside
            )
         {
            var parameters = ctor.Parameters.IsDefaultOrEmpty
                                ? ImmutableArray<DefaultMemberState>.Empty
                                : ImmutableArray.CreateRange(ctor.Parameters, static (p, f) => new DefaultMemberState(f.Create(p.Type), p.Name, ArgumentName.Create(p.Name, renderAsIs: true)), factory);

            var ctorState = new ConstructorState(parameters);
            (ctorStates ??= ImmutableArray.CreateBuilder<ConstructorState>()).Add(ctorState);
         }
      }

      return ctorStates?.DrainToImmutable() ?? [];
   }

   private static bool IsNestedInside(this INamedTypeSymbol nestedType, INamedTypeSymbol type)
   {
      var containingType = nestedType.ContainingType;

      while (containingType != null)
      {
         if (SymbolEqualityComparer.Default.Equals(containingType, type))
         {
            return true;
         }

         containingType = containingType.ContainingType;
      }

      return false;
   }

   public static ImmutableArray<GenericTypeParameterState> GetGenericTypeParameters(this INamedTypeSymbol type)
   {
      return type.TypeParameters.GetGenericTypeParameters();
   }

   public static ImmutableArray<ContainingTypeState> GetContainingTypes(
      this INamedTypeSymbol type,
      CancellationToken cancellationToken = default)
   {
      if (ReferenceEquals(type.ContainingType, null))
         return [];

      var types = ImmutableArray.CreateBuilder<ContainingTypeState>();
      var containingType = type.ContainingType;

      while (containingType != null)
      {
         var typeState = new ContainingTypeState(
            containingType.Name,
            containingType.IsReferenceType,
            containingType.IsRecord,
            containingType.TypeKind == TypeKind.Interface,
            containingType.GetGenericTypeParameters(),
            isUnionDeclaration: containingType.IsUnionDeclaration(cancellationToken));
         types.Add(typeState);
         containingType = containingType.ContainingType;
      }

      types.Reverse();

      return types.DrainToImmutable();
   }

   public static bool HasLowerAccessibility(
      this INamedTypeSymbol type,
      Accessibility accessibility,
      INamedTypeSymbol stopType)
   {
      var containingType = type;

      while (!ReferenceEquals(containingType, null)
             && !SymbolEqualityComparer.Default.Equals(containingType, stopType))
      {
         if (containingType.DeclaredAccessibility < accessibility)
            return true;

         containingType = containingType.ContainingType;
      }

      return false;
   }

   /// <summary>
   /// A union member provider is a public nested interface 'IUnionMembers' that the union type implements, directly or through a base class.
   /// Other shapes with this name are ignored by the compiler.
   /// </summary>
   public static bool HasUnionMemberProvider(this INamedTypeSymbol type)
   {
      var candidates = type.GetTypeMembers("IUnionMembers");

      for (var i = 0; i < candidates.Length; i++)
      {
         var candidate = candidates[i];

         if (candidate.TypeKind != TypeKind.Interface || candidate.DeclaredAccessibility != Accessibility.Public)
            continue;

         for (var j = 0; j < type.AllInterfaces.Length; j++)
         {
            if (SymbolEqualityComparer.Default.Equals(type.AllInterfaces[j], candidate))
               return true;
         }
      }

      return false;
   }

   /// <summary>
   /// Indication whether the type is declared with the C# 15 keyword <c>union</c>.
   /// The type kind must be <c>TypeKind.Struct</c>, which is the type kind of a union declaration in Roslyn 5.12.0, and the keyword of a declaration must have the text <c>union</c>.
   /// The check compares the keyword text, because Roslyn 5.0.0 has neither a syntax kind nor a symbol API for a union declaration.
   /// A Roslyn version that reports another type kind for a union declaration makes this method return <c>false</c> for every union declaration.
   /// A struct or class with <c>System.Runtime.CompilerServices.UnionAttribute</c> is not a union declaration.
   /// </summary>
   public static bool IsUnionDeclaration(this INamedTypeSymbol type, CancellationToken cancellationToken)
   {
      // A union declaration is a struct for the compiler. The type kind needs no syntax, so the method returns for every other type before it reads a declaration.
      if (type.TypeKind != TypeKind.Struct)
         return false;

      for (var i = 0; i < type.DeclaringSyntaxReferences.Length; i++)
      {
         if (type.DeclaringSyntaxReferences[i].GetSyntax(cancellationToken) is TypeDeclarationSyntax tds
             && tds.Keyword.ValueText == Constants.Keywords.UNION)
            return true;
      }

      return false;
   }

   /// <summary>
   /// Returns the first modifier <c>abstract</c> or <c>closed</c> (C# 15) in the declarations of the type, or the default token if there is none.
   /// <c>ISymbol.IsAbstract</c> is <c>true</c> for both modifiers, so only the token tells which one the user wrote.
   /// The check compares the text of <c>closed</c>, because Roslyn 5.0.0 has no syntax kind for it.
   /// Only the first token is returned, also when several declarations carry such a modifier.
   /// </summary>
   public static SyntaxToken FindAbstractOrClosedModifier(this INamedTypeSymbol type, CancellationToken cancellationToken)
   {
      for (var i = 0; i < type.DeclaringSyntaxReferences.Length; i++)
      {
         if (type.DeclaringSyntaxReferences[i].GetSyntax(cancellationToken) is not TypeDeclarationSyntax tds)
            continue;

         for (var j = 0; j < tds.Modifiers.Count; j++)
         {
            var modifier = tds.Modifiers[j];

            if (modifier.IsKind(SyntaxKind.AbstractKeyword) || modifier.Text == Constants.Keywords.CLOSED)
               return modifier;
         }
      }

      return default;
   }

   public static bool HasRegularUnionAttribute(this INamedTypeSymbol type)
   {
      var attributes = type.GetAttributes();

      for (var i = 0; i < attributes.Length; i++)
      {
         if (attributes[i].AttributeClass.IsRegularUnionAttribute())
            return true;
      }

      return false;
   }

   /// <summary>
   /// Returns <c>true</c> when a declaration of the type carries the modifier <c>closed</c> (C# 15). In a compilation with generated code, the generated part counts.
   /// </summary>
   public static bool IsDeclaredClosed(this INamedTypeSymbol type, CancellationToken cancellationToken)
   {
      return type.IsAbstract && type.FindAbstractOrClosedModifier(cancellationToken).Text == Constants.Keywords.CLOSED;
   }

   /// <summary>
   /// Returns <c>true</c> for a type with a regular union attribute that is closed: no declaration carries <c>abstract</c> or <c>closed</c> and
   /// <paramref name="supportsClosedTypes"/> is <c>true</c> (the generated part then declares the type <c>closed</c>), or a declaration carries <c>closed</c>.
   /// The source generator and the analyzer use this condition. A generated part is not required.
   /// </summary>
   public static bool IsClosedRegularUnion(this INamedTypeSymbol type, bool supportsClosedTypes, CancellationToken cancellationToken)
   {
      if (!type.HasRegularUnionAttribute())
         return false;

      return type.IsAbstract ? type.IsDeclaredClosed(cancellationToken) : supportsClosedTypes;
   }

   /// <summary>
   /// Returns <c>true</c> when the type is nested in <paramref name="container"/>, at any depth. The original definitions are compared.
   /// </summary>
   public static bool IsNestedIn(this INamedTypeSymbol type, INamedTypeSymbol container)
   {
      var containerDefinition = container.OriginalDefinition;

      for (var current = type.ContainingType; !ReferenceEquals(current, null); current = current.ContainingType)
      {
         if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, containerDefinition))
            return true;
      }

      return false;
   }

   public static bool IsFileLocalOrNestedInFileLocalType(this INamedTypeSymbol type)
   {
      for (var current = type; !ReferenceEquals(current, null); current = current.ContainingType)
      {
         if (current.IsFileLocal)
            return true;
      }

      return false;
   }

   public static Location GetTypeIdentifierLocation(this INamedTypeSymbol type, CancellationToken cancellationToken)
   {
      Location? inSourceLocation = null;
      Location? fallbackLocation = null;

      for (var i = 0; i < type.DeclaringSyntaxReferences.Length; i++)
      {
         var node = type.DeclaringSyntaxReferences[i].GetSyntax(cancellationToken);

         if (node is TypeDeclarationSyntax tds)
         {
            if (tds.SyntaxTree.IsGeneratedTree(cancellationToken))
               continue;

            return tds.Identifier.GetLocation();
         }

         var location = node.GetLocation();

         if (location.IsInSource)
         {
            inSourceLocation ??= location;
         }
         else
         {
            fallbackLocation ??= location;
         }
      }

      return inSourceLocation ?? fallbackLocation ?? Location.None;
   }

   /// <summary>
   /// Discovers the user's <c>ValidateFactoryArguments</c> implementation (if any) and extracts both the
   /// non-void return type and the additional trailing parameters declared past the fixed prefix.
   /// </summary>
   /// <param name="type">The value object type.</param>
   /// <param name="prefixParameterCount">
   /// Number of fixed leading parameters the generator controls: <c>2</c> for keyed value objects
   /// (<c>ref validationError, ref value</c>); <c>1 + number of assignable members</c> for complex value objects.
   /// </param>
   public static (string? ReturnType, ImmutableArray<ValidateFactoryArgumentsAdditionalParameter> AdditionalParameters) GetValidateFactoryArgumentsInfo(
      this INamedTypeSymbol type,
      int prefixParameterCount)
   {
      var members = type.GetMembers();

      string? returnType = null;
      var additionalParameters = ImmutableArray<ValidateFactoryArgumentsAdditionalParameter>.Empty;
      var foundMethod = false;

      for (var i = 0; i < members.Length; i++)
      {
         var member = members[i];

         if (!member.IsValidateFactoryArgumentsImplementation(out var method))
            continue;

         // The additional parameters belong to the partial hook method (exactly one in practice).
         if (!foundMethod)
         {
            additionalParameters = GetValidateFactoryArgumentsAdditionalParameters(method, prefixParameterCount);
            foundMethod = true;
         }

         // Return type is the first non-void one (kept for backward compatibility with overload resolution).
         if (ReferenceEquals(returnType, null) && method.ReturnType.SpecialType != SpecialType.System_Void)
            returnType = method.ReturnType.ToFullyQualifiedDisplayString();
      }

      return (returnType, additionalParameters);
   }

   private static ImmutableArray<ValidateFactoryArgumentsAdditionalParameter> GetValidateFactoryArgumentsAdditionalParameters(
      IMethodSymbol method,
      int prefixParameterCount)
   {
      var parameters = method.Parameters;

      if (parameters.Length <= prefixParameterCount)
         return ImmutableArray<ValidateFactoryArgumentsAdditionalParameter>.Empty;

      var builder = ImmutableArray.CreateBuilder<ValidateFactoryArgumentsAdditionalParameter>(parameters.Length - prefixParameterCount);

      for (var i = prefixParameterCount; i < parameters.Length; i++)
      {
         var parameter = parameters[i];

         // 'ref'/'out' params and user-written defaults are reported by TTRESG076 and would otherwise be malformed.
         if (parameter.RefKind != RefKind.None || parameter.HasExplicitDefaultValue)
            continue;

         var isReferenceType = parameter.Type.IsReferenceType;
         var typeFullyQualified = parameter.Type.ToFullyQualifiedDisplayString();

         // Reference types are emitted as nullable so the synthesized '= null' default is valid.
         if (isReferenceType && parameter.Type.NullableAnnotation != NullableAnnotation.Annotated)
            typeFullyQualified += "?";

         builder.Add(new ValidateFactoryArgumentsAdditionalParameter(parameter.Name, typeFullyQualified, isReferenceType));
      }

      return builder.Count == builder.Capacity
                ? builder.MoveToImmutable()
                : builder.ToImmutable();
   }
}
