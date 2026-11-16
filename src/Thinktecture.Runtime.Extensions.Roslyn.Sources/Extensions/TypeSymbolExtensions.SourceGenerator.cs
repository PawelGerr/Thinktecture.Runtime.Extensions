using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Thinktecture.CodeAnalysis;

namespace Thinktecture;

public static partial class TypeSymbolExtensions
{
   private static readonly SymbolDisplayFormat _fullyQualifiedDisplayFormat = SymbolDisplayFormat.FullyQualifiedFormat
                                                                                                 .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

   public static string ToFullyQualifiedDisplayString(this ITypeSymbol type)
   {
      return type.ToDisplayString(_fullyQualifiedDisplayFormat);
   }

   public static string ToMinimallyQualifiedDisplayString(this ITypeSymbol type)
   {
      return type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
   }

   public static bool IsNullOrDotnetBaseType([NotNullWhen(false)] this ITypeSymbol? type)
   {
      return ReferenceEquals(type, null)
             || type.SpecialType == SpecialType.System_Object
             || type.SpecialType == SpecialType.System_ValueType
             || type.SpecialType == SpecialType.System_Enum
             || type.SpecialType == SpecialType.System_MulticastDelegate;
   }

   public static bool IsIFormatProvider([NotNullWhen(true)] this ITypeSymbol? type)
   {
      if (ReferenceEquals(type, null) || type.TypeKind == TypeKind.Error)
         return false;

      return type is { Name: "IFormatProvider", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };
   }

   /// <summary>
   /// Keyed or complex value object.
   /// </summary>
   public static bool IsValueObjectType(
      [NotNullWhen(true)] this ITypeSymbol? valueObjectType,
      [NotNullWhen(true)] out AttributeData? valueObjectAttributeBase)
   {
      if (ReferenceEquals(valueObjectType, null) || valueObjectType.SpecialType != SpecialType.None)
      {
         valueObjectAttributeBase = null;
         return false;
      }

      valueObjectAttributeBase = valueObjectType.FindAttribute(static attributeClass => attributeClass.IsKeyedValueObjectAttribute()
                                                                                        || attributeClass.IsComplexValueObjectAttribute());

      return !ReferenceEquals(valueObjectAttributeBase, null);
   }

   public static bool IsKeyedValueObjectType(
      [NotNullWhen(true)] this ITypeSymbol? valueObjectType,
      [NotNullWhen(true)] out AttributeData? valueObjectAttributeBase)
   {
      if (ReferenceEquals(valueObjectType, null) || valueObjectType.SpecialType != SpecialType.None)
      {
         valueObjectAttributeBase = null;
         return false;
      }

      valueObjectAttributeBase = valueObjectType.FindAttribute(static attributeClass => attributeClass.IsKeyedValueObjectAttribute());

      return !ReferenceEquals(valueObjectAttributeBase, null);
   }

   public static bool IsInternalsVisibleToAttribute([NotNullWhen(true)] this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is
      {
         Name: "InternalsVisibleToAttribute",
         ContainingNamespace:
         {
            Name: "CompilerServices",
            ContainingNamespace:
            {
               Name: "Runtime",
               ContainingNamespace:
               {
                  Name: "System",
                  ContainingNamespace.IsGlobalNamespace: true
               }
            }
         }
      };
   }

   /// <summary>
   /// Keyed or keyless Smart Enum.
   /// </summary>
   public static bool IsSmartEnumType(
      [NotNullWhen(true)] this ITypeSymbol? type,
      [NotNullWhen(true)] out AttributeData? smartEnumAttribute)
   {
      if (ReferenceEquals(type, null) || type.SpecialType != SpecialType.None)
      {
         smartEnumAttribute = null;
         return false;
      }

      smartEnumAttribute = type.FindAttribute(static attributeClass => attributeClass.IsSmartEnumAttribute());

      return !ReferenceEquals(smartEnumAttribute, null);
   }

   public static bool IsKeyedValueObjectAttribute([NotNullWhen(true)] this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is { Name: Constants.Attributes.ValueObject.KEYED_NAME, ContainingNamespace: { Name: Constants.Attributes.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true } };
   }

   public static bool IsComplexValueObjectAttribute(this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is { Name: Constants.Attributes.ValueObject.COMPLEX_NAME, ContainingNamespace: { Name: Constants.Attributes.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true } };
   }

   public static bool IsSmartEnumAttribute([NotNullWhen(true)] this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is { Name: Constants.Attributes.SmartEnum.NAME, ContainingNamespace: { Name: Constants.Attributes.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true } };
   }

   public static bool IsObjectFactoryAttribute(this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is { Name: Constants.Attributes.ObjectFactory.NAME, ContainingNamespace: { Name: Constants.Attributes.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true } };
   }

   public static bool IsAdHocUnionAttribute(this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null)
          || attributeType.TypeKind == TypeKind.Error
          || attributeType is not INamedTypeSymbol namedType)
         return false;

      return attributeType.ContainingNamespace is { Name: Constants.Attributes.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true }
             && (
                   attributeType.Name == Constants.Attributes.Union.NAME_AD_HOC
                   // The arm 'NAME' is the generic UnionAttribute.
                   || attributeType.Name == Constants.Attributes.Union.NAME && namedType.Arity > 0
                );
   }

   public static bool IsRegularUnionAttribute(this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null)
          || attributeType.TypeKind == TypeKind.Error
          || attributeType is not INamedTypeSymbol namedType
          || namedType.Arity != 0)
         return false;

      // The arm 'NAME' is the non-generic UnionAttribute.
      return attributeType is
      {
         Name: Constants.Attributes.Union.NAME_REGULAR or Constants.Attributes.Union.NAME,
         ContainingNamespace: { Name: Constants.Attributes.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true }
      };
   }

   public static bool IsAnyUnionAttribute(this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      // The arm 'NAME' is the non-generic UnionAttribute and the generic UnionAttribute.
      return attributeType is
      {
         Name: Constants.Attributes.Union.NAME_REGULAR or Constants.Attributes.Union.NAME or Constants.Attributes.Union.NAME_AD_HOC,
         ContainingNamespace: { Name: Constants.Attributes.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true }
      };
   }

   public static bool IsUnionSwitchMapOverloadAttribute(this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is { Name: Constants.Attributes.UnionSwitchMapOverload.NAME, ContainingNamespace: { Name: Constants.Attributes.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true } };
   }

   public static bool IsThinktectureComponentAttribute(this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      // The arm 'NAME' is the non-generic UnionAttribute and the generic UnionAttribute.
      return attributeType is
      {
         Name: Constants.Attributes.SmartEnum.NAME
         or Constants.Attributes.ValueObject.KEYED_NAME
         or Constants.Attributes.ValueObject.COMPLEX_NAME
         or Constants.Attributes.Union.NAME_REGULAR // regular
         or Constants.Attributes.Union.NAME         // 'UnionAttribute': generic ad-hoc and non-generic regular
         or Constants.Attributes.Union.NAME_AD_HOC, // generic and non-generic ad-hoc
         ContainingNamespace: { Name: Constants.Attributes.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true }
      };
   }

   /// <summary>
   /// Indication whether the type is <c>System.Runtime.CompilerServices.UnionAttribute</c>, which makes a struct or class a C# 15 union.
   /// The check compares the name, because Roslyn 5.0.0 has no symbol API for a union type.
   /// A copy of the attribute that a project declares itself matches as well, because the compiler accepts such a copy.
   /// </summary>
   public static bool IsCompilerUnionAttribute([NotNullWhen(true)] this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is INamedTypeSymbol
      {
         Name: "UnionAttribute",
         Arity: 0,
         ContainingType: null,
         ContainingNamespace:
         {
            Name: "CompilerServices",
            ContainingNamespace:
            {
               Name: "Runtime",
               ContainingNamespace:
               {
                  Name: "System",
                  ContainingNamespace.IsGlobalNamespace: true
               }
            }
         }
      };
   }

   public static bool IsMessagePackKeyAttribute([NotNullWhen(true)] this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is { Name: "KeyAttribute", ContainingNamespace: { Name: "MessagePack", ContainingNamespace.IsGlobalNamespace: true } };
   }

   public static bool IsJsonIgnoreAttribute([NotNullWhen(true)] this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is
      {
         Name: "JsonIgnoreAttribute",
         ContainingNamespace:
         {
            Name: "Serialization",
            ContainingNamespace:
            {
               Name: "Json",
               ContainingNamespace:
               {
                  Name: "Text",
                  ContainingNamespace:
                  {
                     Name: "System",
                     ContainingNamespace.IsGlobalNamespace: true
                  }
               }
            }
         }
      };
   }

   public static bool IsAdHocUnionType(
      [NotNullWhen(true)] this ITypeSymbol? unionType,
      [NotNullWhen(true)] out AttributeData? unionAttribute)
   {
      if (ReferenceEquals(unionType, null) || unionType.SpecialType != SpecialType.None)
      {
         unionAttribute = null;
         return false;
      }

      unionAttribute = unionType.FindAttribute(static attributeClass => attributeClass.IsAdHocUnionAttribute());

      return !ReferenceEquals(unionAttribute, null);
   }

   public static bool IsAnyUnionType(
      [NotNullWhen(true)] this ITypeSymbol? unionType,
      [NotNullWhen(true)] out AttributeData? unionAttribute)
   {
      if (ReferenceEquals(unionType, null) || unionType.SpecialType != SpecialType.None)
      {
         unionAttribute = null;
         return false;
      }

      unionAttribute = unionType.FindAttribute(static attributeClass => attributeClass.IsAnyUnionAttribute());

      return !ReferenceEquals(unionAttribute, null);
   }

   public static bool IsMemberEqualityComparerAttribute(this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is { Name: "MemberEqualityComparerAttribute" or "ValueObjectMemberEqualityComparerAttribute", ContainingNamespace: { Name: "Thinktecture", ContainingNamespace.IsGlobalNamespace: true } };
   }

   public static bool IsMemberIgnoreAttribute(this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is { Name: "IgnoreMemberAttribute" or "ValueObjectMemberIgnoreAttribute", ContainingNamespace: { Name: "Thinktecture", ContainingNamespace.IsGlobalNamespace: true } };
   }

   public static bool IsUseDelegateFromConstructorAttribute(this ITypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is { Name: Constants.Attributes.UseDelegateFromConstructor.NAME, ContainingNamespace: { Name: "Thinktecture", ContainingNamespace.IsGlobalNamespace: true } };
   }

   public static bool IsSmartEnum(
      [NotNullWhen(true)] this ITypeSymbol? enumType,
      [NotNullWhen(true)] out AttributeData? smartEnumAttribute)
   {
      if (ReferenceEquals(enumType, null) || enumType.SpecialType != SpecialType.None)
      {
         smartEnumAttribute = null;
         return false;
      }

      smartEnumAttribute = enumType.FindAttribute(static attributeClass => attributeClass.IsSmartEnumAttribute());

      return !ReferenceEquals(smartEnumAttribute, null);
   }

   public static bool IsMessagePackFormatterAttribute(this ITypeSymbol type)
   {
      return type is
      {
         Name: "MessagePackFormatterAttribute",
         ContainingNamespace: { Name: "MessagePack", ContainingNamespace.IsGlobalNamespace: true }
      };
   }

   public static bool IsObjectFactoryAttribute(this INamedTypeSymbol? type)
   {
      return type is
      {
         Name: Constants.Attributes.ObjectFactory.NAME,
         TypeArguments.Length: 1,
         ContainingNamespace: { Name: "Thinktecture", ContainingNamespace.IsGlobalNamespace: true }
      };
   }

   public static bool IsObjectFactoryInterface(this INamedTypeSymbol type)
   {
      return type is
      {
         Name: Constants.Interfaces.ObjectFactory.NAME,
         TypeArguments.Length: 3,
         ContainingNamespace: { Name: Constants.Interfaces.ObjectFactory.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true }
      };
   }

   public static bool IsConvertibleInterface(this INamedTypeSymbol type)
   {
      return type is
      {
         Name: Constants.Interfaces.Convertible.NAME,
         TypeArguments.Length: 1,
         ContainingNamespace: { Name: Constants.Interfaces.Convertible.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true }
      };
   }

   public static bool IsValidationErrorAttribute(this INamedTypeSymbol type)
   {
      return type is
      {
         Name: "ValidationErrorAttribute" or "ValueObjectValidationErrorAttribute",
         TypeArguments.Length: 1,
         ContainingNamespace: { Name: "Thinktecture", ContainingNamespace.IsGlobalNamespace: true }
      };
   }

   public static bool IsDefaultValidationErrorType(this ITypeSymbol type)
   {
      return type is { Name: Constants.ValidationError.NAME, ContainingNamespace: { Name: Constants.ValidationError.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true } };
   }

   public static bool IsKeyMemberComparerAttribute(this INamedTypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is
      {
         Name: "KeyMemberComparerAttribute" or "ValueObjectKeyMemberComparerAttribute",
         TypeArguments.Length: 2,
         ContainingNamespace: { Name: "Thinktecture", ContainingNamespace.IsGlobalNamespace: true }
      };
   }

   public static bool IsKeyMemberEqualityComparerAttribute(this INamedTypeSymbol? attributeType)
   {
      if (ReferenceEquals(attributeType, null) || attributeType.TypeKind == TypeKind.Error)
         return false;

      return attributeType is
      {
         Name: "KeyMemberEqualityComparerAttribute" or "ValueObjectKeyMemberEqualityComparerAttribute",
         TypeArguments.Length: 2,
         ContainingNamespace: { Name: "Thinktecture", ContainingNamespace.IsGlobalNamespace: true }
      };
   }

   public static bool IsStructLayoutAttribute(this ITypeSymbol type)
   {
      return type is
      {
         Name: "StructLayoutAttribute",
         ContainingNamespace:
         {
            Name: "InteropServices",
            ContainingNamespace:
            {
               Name: "Runtime",
               ContainingNamespace:
               {
                  Name: "System",
                  ContainingNamespace.IsGlobalNamespace: true
               }
            }
         }
      };
   }

   public static bool IsNewtonsoftJsonConverterAttribute(this ITypeSymbol type)
   {
      return type is
      {
         Name: "JsonConverterAttribute",
         ContainingNamespace:
         {
            Name: "Json",
            ContainingNamespace:
            {
               Name: "Newtonsoft",
               ContainingNamespace.IsGlobalNamespace: true
            }
         }
      };
   }

   public static bool IsJsonConverterAttribute(this ITypeSymbol type)
   {
      return type is
      {
         Name: "JsonConverterAttribute",
         ContainingNamespace:
         {
            Name: "Serialization",
            ContainingNamespace:
            {
               Name: "Json",
               ContainingNamespace:
               {
                  Name: "Text",
                  ContainingNamespace:
                  {
                     Name: "System",
                     ContainingNamespace.IsGlobalNamespace: true
                  }
               }
            }
         }
      };
   }

   public static ImmutableArray<IFieldSymbol> GetEnumItems(this ITypeSymbol enumType)
   {
      return enumType.GetMembers()
                     .SelectWhere(static (ISymbol m, ITypeSymbol type, [MaybeNullWhen(false)] out IFieldSymbol result) =>
                     {
                        if (!m.IsStatic || m is not IFieldSymbol field || field.IsImplicitlyDeclared) // skip backing fields
                        {
                           result = null;
                           return false;
                        }

                        if (SymbolEqualityComparer.Default.Equals(field.Type, type)
                            && !field.IsIgnored())
                        {
                           result = field;
                           return true;
                        }

                        result = null;
                        return false;
                     }, enumType);
   }

   public static bool IsFormattableInterface(this INamedTypeSymbol @interface)
   {
      return @interface is { Name: "IFormattable", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };
   }

   public static bool IsComparableInterface(this INamedTypeSymbol @interface, ITypeSymbol genericTypeParameter)
   {
      return @interface is { Name: "IComparable", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } }
             && (!@interface.IsGenericType || (@interface.IsGenericType && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], genericTypeParameter)));
   }

   public static bool IsParsableInterface(this INamedTypeSymbol @interface, ITypeSymbol genericTypeParameter)
   {
      return @interface is
             {
                Name: "IParsable",
                ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true },
                IsGenericType: true
             }
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], genericTypeParameter);
   }

   public static bool IsSpanParsableInterface(this INamedTypeSymbol @interface, ITypeSymbol genericTypeParameter)
   {
      return @interface is
             {
                Name: "ISpanParsable",
                ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true },
                TypeArguments: { IsDefaultOrEmpty: false, Length: 1 }
             }
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], genericTypeParameter);
   }

   public static bool IsReadOnlySpanOfChar(this ITypeSymbol type)
   {
      return type is INamedTypeSymbol
             {
                Name: "ReadOnlySpan",
                ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true },
                TypeArguments: { IsDefaultOrEmpty: false, Length: 1 }
             } namedType
             && namedType.TypeArguments[0].SpecialType == SpecialType.System_Char;
   }

   public static bool IsIAdditionOperators(this INamedTypeSymbol @interface, ITypeSymbol genericTypeParameter)
   {
      return @interface is
             {
                Name: "IAdditionOperators",
                ContainingNamespace: { Name: "Numerics", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } },
                IsGenericType: true,
                TypeArguments: { IsDefaultOrEmpty: false, Length: 3 }
             }
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], genericTypeParameter)
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[1], genericTypeParameter)
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[2], genericTypeParameter);
   }

   public static bool IsISubtractionOperators(this INamedTypeSymbol @interface, ITypeSymbol genericTypeParameter)
   {
      return @interface is
             {
                Name: "ISubtractionOperators",
                ContainingNamespace: { Name: "Numerics", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } },
                IsGenericType: true,
                TypeArguments: { IsDefaultOrEmpty: false, Length: 3 }
             }
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], genericTypeParameter)
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[1], genericTypeParameter)
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[2], genericTypeParameter);
   }

   public static bool IsIMultiplyOperators(this INamedTypeSymbol @interface, ITypeSymbol genericTypeParameter)
   {
      return @interface is
             {
                Name: "IMultiplyOperators",
                ContainingNamespace: { Name: "Numerics", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } },
                IsGenericType: true,
                TypeArguments: { IsDefaultOrEmpty: false, Length: 3 }
             }
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], genericTypeParameter)
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[1], genericTypeParameter)
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[2], genericTypeParameter);
   }

   public static bool IsIDivisionOperators(this INamedTypeSymbol @interface, ITypeSymbol genericTypeParameter)
   {
      return @interface is
             {
                Name: "IDivisionOperators",
                ContainingNamespace: { Name: "Numerics", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } },
                IsGenericType: true,
                TypeArguments: { IsDefaultOrEmpty: false, Length: 3 }
             }
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], genericTypeParameter)
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[1], genericTypeParameter)
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[2], genericTypeParameter);
   }

   public static bool IsIComparisonOperators(this INamedTypeSymbol @interface, ITypeSymbol genericTypeParameter)
   {
      return @interface is
             {
                Name: "IComparisonOperators",
                ContainingNamespace: { Name: "Numerics", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } },
                IsGenericType: true,
                TypeArguments: { IsDefaultOrEmpty: false, Length: 3 }
             }
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], genericTypeParameter)
             && SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[1], genericTypeParameter)
             && @interface.TypeArguments[2].SpecialType == SpecialType.System_Boolean;
   }

   public static INamedTypeSymbol GetGenericTypeDefinition(
      this INamedTypeSymbol type)
   {
      return type is { IsGenericType: true, IsUnboundGenericType: false }
                ? type.ConstructUnboundGenericType()
                : type;
   }

   public static IReadOnlyList<DerivedTypeInfo> FindDerivedInnerTypes(
      this INamedTypeSymbol baseType)
   {
      List<DerivedTypeInfo>? derivedTypes = null;

      FindDerivedInnerTypes(
         baseType,
         0,
         (baseType, baseType.GetGenericTypeDefinition()),
         ref derivedTypes);

      return derivedTypes ?? (IReadOnlyList<DerivedTypeInfo>)[];
   }

   private static void FindDerivedInnerTypes(
      INamedTypeSymbol typeToCheck,
      int currentLevel,
      (INamedTypeSymbol Type, INamedTypeSymbol TypeDef) baseType,
      ref List<DerivedTypeInfo>? derivedTypes)
   {
      currentLevel++;

      var types = typeToCheck.GetTypeMembers();

      if (types.IsDefaultOrEmpty)
         return;

      for (var i = 0; i < types.Length; i++)
      {
         var innerType = types[i];

         // derived types can be classes only
         if (innerType.TypeKind is not TypeKind.Class)
            continue;

         if (IsDerivedFrom(innerType, baseType))
         {
            (derivedTypes ??= []).Add(new(innerType, innerType.GetGenericTypeDefinition(), currentLevel));
         }

         FindDerivedInnerTypes(innerType, currentLevel, baseType, ref derivedTypes);
      }
   }

   public static bool IsDerivedFrom(
      this ITypeSymbol? type,
      (INamedTypeSymbol Type, INamedTypeSymbol TypeDef) baseType)
   {
      while (!type.IsNullOrDotnetBaseType())
      {
         if (baseType.Type.TypeKind == TypeKind.Interface)
         {
            for (var i = 0; i < type.Interfaces.Length; i++)
            {
               if (SymbolEqualityComparer.Default.Equals(type.Interfaces[i], baseType.Type))
                  return true;
            }
         }
         else if (SymbolEqualityComparer.Default.Equals(type.BaseType?.GetGenericTypeDefinition(), baseType.TypeDef))
         {
            return true;
         }

         type = type.BaseType;
      }

      return false;
   }

   public static IEnumerable<InstanceMemberInfo> GetAssignableFieldsAndPropertiesAndCheckForReadOnly(
      this ITypeSymbol type,
      TypedMemberStateFactory factory,
      bool instanceMembersOnly,
      bool populateValueObjectMemberSettings,
      CancellationToken cancellationToken,
      SymbolAnalysisContext? reportDiagnostic = null)
   {
      var allowedCaptureSymbols = reportDiagnostic is not null;

      return type.IterateAssignableFieldsAndPropertiesAndCheckForReadOnly(instanceMembersOnly, cancellationToken, null, reportDiagnostic)
                 .Select(tuple =>
                 {
                    return tuple switch
                    {
                       ({ } field, _) => InstanceMemberInfo.CreateOrNull(factory, field, populateValueObjectMemberSettings, allowedCaptureSymbols),
                       (_, { } property) => InstanceMemberInfo.CreateOrNull(factory, property, populateValueObjectMemberSettings, allowedCaptureSymbols),
                       _ => throw new Exception("Either field or property must be set.")
                    };
                 })
                 .Where(m => !ReferenceEquals(m, null))!;
   }

   public static IEnumerable<(IFieldSymbol? Field, IPropertySymbol? Property)> IterateAssignableFieldsAndPropertiesAndCheckForReadOnly(
      this ITypeSymbol type,
      bool instanceMembersOnly,
      CancellationToken cancellationToken,
      Location? locationOfDerivedType = null,
      SymbolAnalysisContext? reportDiagnostic = null)
   {
      void ReportField(IFieldSymbol field)
      {
         if (reportDiagnostic is null)
            return;

         DiagnosticDescriptor descriptor;
         Location location;

         if (ReferenceEquals(locationOfDerivedType, null))
         {
            descriptor = DiagnosticsDescriptors.FieldMustBeReadOnly;
            location = field.GetFieldLocation(cancellationToken);
         }
         else
         {
            descriptor = DiagnosticsDescriptors.BaseClassFieldMustBeReadOnly;
            location = locationOfDerivedType;
         }

         reportDiagnostic.Value.ReportDiagnostic(Diagnostic.Create(descriptor, location, field.Name, type.Name));
      }

      void ReportPropertyMustBeReadOnly(IPropertySymbol property, DiagnosticSeverity? severity = null)
      {
         if (reportDiagnostic is null)
            return;

         DiagnosticDescriptor descriptor;
         Location location;

         if (ReferenceEquals(locationOfDerivedType, null))
         {
            descriptor = DiagnosticsDescriptors.PropertyMustBeReadOnly;
            location = property.GetPropertyLocation(PropertyDeclarationSyntaxKind.All, cancellationToken);
         }
         else
         {
            descriptor = DiagnosticsDescriptors.BaseClassPropertyMustBeReadOnly;
            location = locationOfDerivedType;
         }

         reportDiagnostic.Value.ReportDiagnostic(Diagnostic.Create(descriptor, location, effectiveSeverity: severity ?? descriptor.DefaultSeverity, null, null, messageArgs: [property.Name, type.Name]));
      }

      void ReportPropertyInitAccessorMustBePrivate(IPropertySymbol property)
      {
         if (reportDiagnostic is null)
            return;

         var descriptor = DiagnosticsDescriptors.InitAccessorMustBePrivate;
         var location = property.GetPropertyLocation(PropertyDeclarationSyntaxKind.All, cancellationToken);

         reportDiagnostic.Value.ReportDiagnostic(Diagnostic.Create(descriptor, location, effectiveSeverity: descriptor.DefaultSeverity, null, null, messageArgs: [property.Name, type.Name]));
      }

      return type.GetMembers()
                 .Select(member =>
                 {
                    if ((instanceMembersOnly && member.IsStatic) || !member.CanBeReferencedByName)
                       return ((IFieldSymbol?, IPropertySymbol?)?)null;

                    switch (member)
                    {
                       case IFieldSymbol field:
                       {
                          if (field.IsConst || field.IsIgnored())
                             return null;

                          if (field is { IsReadOnly: false })
                             ReportField(field);

                          return (field, null);
                       }

                       case IPropertySymbol property:
                       {
                          if (property.IsIgnored())
                             return null;

                          // Skip EqualityContract property from records
                          if (property.Name == "EqualityContract" && property.IsVirtual && property.ContainingType.IsRecord)
                             return null;

                          // other assembly
                          if (property.DeclaringSyntaxReferences.IsDefaultOrEmpty)
                          {
                             if (property is { IsReadOnly: false, IsWriteOnly: false })
                                ReportPropertyMustBeReadOnly(property, DiagnosticSeverity.Warning);
                          }
                          // same assembly
                          else
                          {
                             var syntax = (PropertyDeclarationSyntax)property.DeclaringSyntaxReferences.Single().GetSyntax(cancellationToken);

                             // public int Foo => 42; (exclude) OR public int Foo => field; (include)
                             if (!ReferenceEquals(syntax.ExpressionBody, null))
                             {
                                var hasFieldKeyword = syntax.ExpressionBody.DescendantTokens().Any(t => t.IsKind(SyntaxKind.FieldKeyword) || (t.IsKind(SyntaxKind.IdentifierToken) && t.ValueText == "field"));

                                if (!hasFieldKeyword)
                                   return null;

                                // Has field keyword in expression body, include it
                                return (null, property);
                             }

                             if (ReferenceEquals(syntax.AccessorList, null))
                                return null;

                             AccessorDeclarationSyntax? getter = null;
                             AccessorDeclarationSyntax? setter = null;
                             AccessorDeclarationSyntax? init = null;

                             foreach (var accessor in syntax.AccessorList.Accessors)
                             {
                                switch ((SyntaxKind)accessor.RawKind)
                                {
                                   case SyntaxKind.GetAccessorDeclaration:
                                      getter = accessor;
                                      break;
                                   case SyntaxKind.SetAccessorDeclaration:
                                      setter = accessor;
                                      break;
                                   case SyntaxKind.InitAccessorDeclaration:
                                      init = accessor;
                                      break;
                                }
                             }

                             // public int Foo { get { return 42; } }
                             // public int Foo { get => 42; }
                             // public int Foo { get => _foo; }
                             // If we have 'init' or use the keyword "field" ({ get => field; }) then continue checks
                             if (!IsDefaultAccessorOrWithFieldKeyword(getter) && ReferenceEquals(init, null))
                                return null;

                             if (!ReferenceEquals(property.SetMethod, null))
                             {
                                // there can be init, setter or none of them
                                if (!ReferenceEquals(init, null))
                                {
                                   if (property.DeclaredAccessibility != Accessibility.Private
                                       && property.SetMethod.DeclaredAccessibility != Accessibility.Private)
                                   {
                                      ReportPropertyInitAccessorMustBePrivate(property);
                                   }
                                }
                                else if (!ReferenceEquals(setter, null))
                                {
                                   if (!IsDefaultAccessorOrWithFieldKeyword(setter))
                                      return null;

                                   ReportPropertyMustBeReadOnly(property);
                                }
                             }
                          }

                          return (null, property);
                       }

                       default:
                          return null;
                    }
                 })
                 .Where(m => m is not null)
                 .Select(m => m!.Value);
   }

   private static bool IsDefaultAccessorOrWithFieldKeyword(AccessorDeclarationSyntax? accessor)
   {
      if (ReferenceEquals(accessor, null))
         return false;

      // Check for field keyword in regular body (if present)
      var hasBodyWithField = !ReferenceEquals(accessor.Body, null) && accessor.Body.DescendantTokens().Any(t => t.IsKind(SyntaxKind.FieldKeyword) || (t.IsKind(SyntaxKind.IdentifierToken) && t.ValueText == "field"));

      // Check for field keyword in expression body (if present)
      var hasExpressionBodyWithField = !ReferenceEquals(accessor.ExpressionBody, null) && accessor.ExpressionBody.DescendantTokens().Any(t => t.IsKind(SyntaxKind.FieldKeyword) || (t.IsKind(SyntaxKind.IdentifierToken) && t.ValueText == "field"));

      // Check for default accessor (no body and no expression body - auto-implemented)
      var isDefaultAccessor = ReferenceEquals(accessor.Body, null) && ReferenceEquals(accessor.ExpressionBody, null);

      return isDefaultAccessor || hasBodyWithField || hasExpressionBodyWithField;
   }

   public static ImmutableArray<DelegateMethodState> GetDelegateMethods(
      this INamedTypeSymbol typeSymbol)
   {
      ImmutableArray<DelegateMethodState>.Builder? methodStates = null;

      foreach (var member in typeSymbol.GetMembers())
      {
         if (member is not IMethodSymbol methodSymbol)
            continue;

         if (!methodSymbol.IsPartialDefinition)
            continue;

         if (!methodSymbol.TypeParameters.IsDefaultOrEmpty)
            continue;

         var useDelegateFromConstructorAttribute = methodSymbol.FindAttribute(a => a.IsUseDelegateFromConstructorAttribute());

         if (useDelegateFromConstructorAttribute == null)
            continue;

         var methodName = methodSymbol.Name;
         var returnType = methodSymbol.ReturnType.SpecialType == SpecialType.System_Void
                             ? null
                             : methodSymbol.ReturnType.ToFullyQualifiedDisplayString();

         var parameters = methodSymbol.Parameters.Length == 0
                             ? []
                             : ImmutableArray.CreateRange(methodSymbol.Parameters,
                                                          static p => new ParameterState(
                                                             p.Name,
                                                             p.Type.ToFullyQualifiedDisplayString(),
                                                             p.RefKind));

         var customDelegateName = useDelegateFromConstructorAttribute.FindDelegateName();

         var methodState = new DelegateMethodState(
            methodSymbol.DeclaredAccessibility,
            methodName,
            returnType,
            parameters,
            customDelegateName);

         (methodStates ??= ImmutableArray.CreateBuilder<DelegateMethodState>()).Add(methodState);
      }

      return methodStates?.DrainToImmutable() ?? [];
   }

   public static bool HasRequiredMembers(this INamedTypeSymbol type)
   {
      var typeToCheck = type;

      while (!ReferenceEquals(typeToCheck, null))
      {
         var members = typeToCheck.GetMembers();

         for (var i = 0; i < members.Length; i++)
         {
            switch (members[i])
            {
               case IPropertySymbol { IsRequired: true }:
               case IFieldSymbol { IsRequired: true }:
                  return true;
            }
         }

         typeToCheck = typeToCheck.BaseType;
      }

      return false;
   }

   public static bool TryBuildMemberName(
      this INamedTypeSymbol type,
      [MaybeNullWhen(false)] out string name)
   {
      if (type.TypeKind == TypeKind.Error)
      {
         name = null;
         return false;
      }

      if (!type.IsGenericType)
      {
         if (type.Name.Length == 0)
         {
            name = null;
            return false;
         }

         name = type.Name;
         return true;
      }

      var typeArguments = type.TypeArguments;

      // Perf optimization
      if (typeArguments.Length == 1)
      {
         if (!typeArguments[0].TryBuildMemberName(out var typeArgumentName))
         {
            name = null;
            return false;
         }

         name = $"{type.Name}Of{typeArgumentName}";
         return true;
      }

      var typeArgumentNames = new string[typeArguments.Length];

      for (var i = 0; i < typeArguments.Length; i++)
      {
         var typeArgument = typeArguments[i];

         if (!typeArgument.TryBuildMemberName(out var typeArgumentName))
         {
            name = null;
            return false;
         }

         typeArgumentNames[i] = typeArgumentName;
      }

      name = $"{type.Name}Of{String.Join(String.Empty, typeArgumentNames)}";
      return true;
   }

   public static bool TryBuildMemberName(
      this IArrayTypeSymbol type,
      [MaybeNullWhen(false)] out string name)
   {
      if (!type.ElementType.TryBuildMemberName(out var elementName))
      {
         name = null;
         return false;
      }

      name = type.Rank switch
      {
         1 => $"{elementName}Array",
         _ => $"{elementName}Array{type.Rank}D"
      };
      return true;
   }

   public static bool TryBuildMemberName(
      this ITypeParameterSymbol type,
      [MaybeNullWhen(false)] out string name)
   {
      name = type.Name;
      return true;
   }

   public static bool TryBuildMemberName(
      this ITypeSymbol type,
      [MaybeNullWhen(false)] out string name)
   {
      name = null;

      return type switch
      {
         IArrayTypeSymbol arrayTypeSymbol => TryBuildMemberName(arrayTypeSymbol, out name),
         INamedTypeSymbol namedTypeSymbol => TryBuildMemberName(namedTypeSymbol, out name),
         ITypeParameterSymbol typeParameterSymbol => TryBuildMemberName(typeParameterSymbol, out name),
         _ => false
      };
   }

   public static bool IsIDisallowDefaultValue(this ITypeSymbol? type)
   {
      if (type is not INamedTypeSymbol namedType)
         return false;

      return namedType is
      {
         TypeKind: TypeKind.Interface,
         Arity: 0,             // not generic
         ContainingType: null, // not nested
         Name: Constants.Interfaces.IDisallowDefaultValue.NAME,
         ContainingNamespace: { Name: Constants.Interfaces.IDisallowDefaultValue.NAMESPACE, ContainingNamespace.IsGlobalNamespace: true }
      };
   }

   public static bool ImplementsIDisallowDefaultValue(this ITypeSymbol type)
   {
      for (var i = 0; i < type.AllInterfaces.Length; i++)
      {
         var @interface = type.AllInterfaces[i];

         if (@interface.IsIDisallowDefaultValue())
            return true;
      }

      return false;
   }

   public static bool HasValidateMethod(
      this ITypeSymbol objectType,
      ITypeSymbol valueType,
      ITypeSymbol? validationError)
   {
      var members = objectType.GetMembers();

      for (var i = 0; i < members.Length; i++)
      {
         var member = members[i];

         if (member is not IMethodSymbol method)
            continue;

         if (!method.IsStatic)
            continue;

         if (method.Parameters.Length != 3)
            continue;

         if (method.MethodKind == MethodKind.ExplicitInterfaceImplementation)
         {
            var foundInterface = false;

            for (var j = 0; j < method.ExplicitInterfaceImplementations.Length; j++)
            {
               var interfaceMember = method.ExplicitInterfaceImplementations[j];

               if (interfaceMember.Name == Constants.Methods.VALIDATE
                   && interfaceMember.ContainingType.IsObjectFactoryInterface()
                   && SymbolEqualityComparer.Default.Equals(interfaceMember.ContainingType.TypeArguments[0], objectType)
                   && SymbolEqualityComparer.Default.Equals(interfaceMember.ContainingType.TypeArguments[1], valueType)
                   && (!ReferenceEquals(validationError, null)
                          ? SymbolEqualityComparer.Default.Equals(interfaceMember.ContainingType.TypeArguments[2], validationError)
                          : interfaceMember.ContainingType.TypeArguments[2].IsDefaultValidationErrorType())
                   && !ReferenceEquals(objectType.FindImplementationForInterfaceMember(interfaceMember), null))
               {
                  foundInterface = true;
                  break;
               }
            }

            if (!foundInterface)
               continue;
         }
         else if (method.MethodKind != MethodKind.Ordinary || method.Name != Constants.Methods.VALIDATE)
         {
            continue;
         }

         // Check parameter 1: TValue? value
         if (!SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, valueType))
            continue;

         // Check parameter 2: IFormatProvider? provider
         if (!method.Parameters[1].Type.IsIFormatProvider())
            continue;

         // Check parameter 3: out T? item (or out T item for structs)
         var outParam = method.Parameters[2];

         if (outParam.RefKind != RefKind.Out)
            continue;

         if (!SymbolEqualityComparer.Default.Equals(outParam.Type, objectType))
            continue;

         // Check return type (validation error type)
         if (!ReferenceEquals(validationError, null))
         {
            if (!SymbolEqualityComparer.Default.Equals(validationError, method.ReturnType))
               continue;
         }
         else if (!method.ReturnType.IsDefaultValidationErrorType())
         {
            continue;
         }

         return true;
      }

      return false;
   }

   public static bool HasToValueMethod(
      this ITypeSymbol objectType,
      ITypeSymbol valueType)
   {
      var members = objectType.GetMembers();

      for (var i = 0; i < members.Length; i++)
      {
         var member = members[i];

         if (member is not IMethodSymbol method)
            continue;

         if (method.IsStatic)
            continue;

         if (!method.Parameters.IsEmpty)
            continue;

         if (method.MethodKind == MethodKind.ExplicitInterfaceImplementation)
         {
            var foundInterface = false;

            for (var j = 0; j < method.ExplicitInterfaceImplementations.Length; j++)
            {
               var interfaceMember = method.ExplicitInterfaceImplementations[j];

               if (interfaceMember.Name == Constants.Methods.TO_VALUE
                   && interfaceMember.ContainingType.IsConvertibleInterface()
                   && SymbolEqualityComparer.Default.Equals(interfaceMember.ContainingType.TypeArguments[0], valueType)
                   && !ReferenceEquals(objectType.FindImplementationForInterfaceMember(interfaceMember), null))
               {
                  foundInterface = true;
                  break;
               }
            }

            if (!foundInterface)
               continue;
         }
         else if (method.MethodKind != MethodKind.Ordinary || method.Name != Constants.Methods.TO_VALUE)
         {
            continue;
         }

         // Check return type: TValue (ignoring nullability)
         if (!SymbolEqualityComparer.Default.Equals(method.ReturnType, valueType))
            continue;

         // Found a matching ToValue method
         return true;
      }

      return false;
   }
}
