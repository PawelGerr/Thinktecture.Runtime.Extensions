using System.Globalization;
using System.Text;
using Thinktecture.CodeAnalysis;

namespace Thinktecture;

public static class StringBuilderExtensions
{
   public static void GenerateStructLayoutAttributeIfRequired(this StringBuilder sb, bool isReferenceType, bool hasStructLayoutAttribute)
   {
      if (!isReferenceType && !hasStructLayoutAttribute)
      {
         sb.Append("\n   [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Auto)]");
      }
   }

   public static StringBuilder AppendConversionOperator(
      this StringBuilder sb,
      ConversionOperatorsGeneration operatorsGeneration)
   {
      switch (operatorsGeneration)
      {
         case ConversionOperatorsGeneration.None:
            break;
         case ConversionOperatorsGeneration.Implicit:
            sb.Append("implicit");
            break;
         case ConversionOperatorsGeneration.Explicit:
            sb.Append("explicit");
            break;
      }

      return sb;
   }

   public static StringBuilder RenderAccessModifier(
      this StringBuilder sb,
      AccessModifier accessModifier)
   {
      switch (accessModifier)
      {
         case AccessModifier.Private:
            sb.Append("private");
            break;
         case AccessModifier.Protected:
            sb.Append("protected");
            break;
         case AccessModifier.Internal:
            sb.Append("internal");
            break;
         case AccessModifier.Public:
            sb.Append("public");
            break;
         case AccessModifier.PrivateProtected:
            sb.Append("private protected");
            break;
         case AccessModifier.ProtectedInternal:
            sb.Append("protected internal");
            break;
      }

      return sb;
   }

   /// <summary>
   /// Renders the least accessibility found in <paramref name="accessibilities"/>. A generated Switch or Map takes
   /// every member type as a delegate parameter, so the method must not be more accessible than the least accessible
   /// of those types. Otherwise the generated code does not compile (CS0051).
   /// </summary>
   public static StringBuilder RenderLeastAccessibility(
      this StringBuilder sb,
      IEnumerable<Accessibility> accessibilities)
   {
      var least = Accessibility.Public;
      var hasProtected = false;
      var hasInternal = false;

      foreach (var accessibility in accessibilities)
      {
         // Type parameters and similar members carry no accessibility of their own.
         if (accessibility == Accessibility.NotApplicable)
            continue;

         hasProtected |= accessibility == Accessibility.Protected;
         hasInternal |= accessibility == Accessibility.Internal;

         if (accessibility < least)
            least = accessibility;
      }

      // 'protected' and 'internal' are not ordered relative to each other, so the loop above cannot find their
      // intersection. That intersection is 'private protected'.
      if (hasProtected && hasInternal && least > Accessibility.ProtectedAndInternal)
         least = Accessibility.ProtectedAndInternal;

      return sb.Append(least switch
                       {
                          Accessibility.Private => "private",
                          Accessibility.ProtectedAndInternal => "private protected",
                          Accessibility.Protected => "protected",
                          Accessibility.Internal => "internal",
                          Accessibility.ProtectedOrInternal => "protected internal",
                          _ => "public"
                       });
   }

   public static StringBuilder AppendAccessModifier(
      this StringBuilder sb,
      UnionConstructorAccessModifier accessModifier)
   {
      switch (accessModifier)
      {
         case UnionConstructorAccessModifier.Private:
            sb.Append("private");
            break;
         case UnionConstructorAccessModifier.Internal:
            sb.Append("internal");
            break;
         case UnionConstructorAccessModifier.Public:
            sb.Append("public");
            break;
      }

      return sb;
   }

   public static StringBuilder AppendAccessibility(
      this StringBuilder sb,
      Accessibility accessibility)
   {
      switch (accessibility)
      {
         case Accessibility.NotApplicable:
            break;
         case Accessibility.Private:
            sb.Append("private");
            break;
         case Accessibility.ProtectedAndInternal:
            sb.Append("private protected");
            break;
         case Accessibility.Protected:
            sb.Append("protected");
            break;
         case Accessibility.Internal:
            sb.Append("internal");
            break;
         case Accessibility.ProtectedOrInternal:
            sb.Append("protected internal");
            break;
         case Accessibility.Public:
            sb.Append("public");
            break;
      }

      return sb;
   }

   public static StringBuilder RenderArguments(
      this StringBuilder sb,
      ImmutableArray<InstanceMemberInfo> members,
      string? prefix = null,
      string? comma = ", ",
      bool leadingComma = false)
   {
      for (var i = 0; i < members.Length; i++)
      {
         if (leadingComma || i > 0)
            sb.Append(comma);

         sb.RenderArgument(members[i], prefix);
      }

      return sb;
   }

   public static StringBuilder RenderArgument(
      this StringBuilder sb,
      IMemberState member,
      string? prefix = null)
   {
      return sb.Append(prefix).AppendEscaped(member.ArgumentName);
   }

   public static StringBuilder RenderArgumentsWithType(
      this StringBuilder sb,
      ImmutableArray<InstanceMemberInfo> members,
      string? prefix = null,
      string comma = ", ",
      bool leadingComma = false,
      bool trailingComma = false,
      bool useNullableTypes = false)
   {
      for (var i = 0; i < members.Length; i++)
      {
         if (leadingComma || i > 0)
            sb.Append(comma);

         sb.RenderArgumentWithType(members[i], prefix, useNullableTypes);
      }

      if (trailingComma && members.Length > 0)
         sb.Append(comma);

      return sb;
   }

   public static StringBuilder RenderArgumentWithType(
      this StringBuilder sb,
      IMemberState member,
      string? prefix = null,
      bool useNullableTypes = false)
   {
      sb.Append(prefix).AppendTypeFullyQualified(member);

      if (useNullableTypes && !member.IsNullableStruct)
         sb.Append("?");

      return sb.Append(' ').AppendEscaped(member.ArgumentName);
   }

   public static StringBuilder AppendEscaped(
      this StringBuilder sb,
      string argName)
   {
      return sb.Append("@").Append(argName);
   }

   /// <summary>
   /// Appends the start of a generated null check. A reference type operand gets <c>ReferenceEquals</c>,
   /// because a pattern on a C# 15 union type tests the content and not the reference. A <c>Nullable&lt;T&gt;</c>
   /// operand gets <c>HasValue</c>, because a pattern on a <c>Nullable&lt;T&gt;</c> of a struct union tests the
   /// content of the union. Any other operand keeps the pattern, which <see cref="AppendNullCheckSuffix"/> appends,
   /// because <c>ReferenceEquals</c> would box it.
   /// </summary>
   public static StringBuilder AppendNullCheckPrefix(this StringBuilder sb, bool isReferenceType, bool isNullableStruct, bool negate = false)
   {
      if (isReferenceType)
         return sb.Append(negate ? "!global::System.Object.ReferenceEquals(" : "global::System.Object.ReferenceEquals(");

      if (isNullableStruct && !negate)
         sb.Append("!");

      return sb;
   }

   /// <summary>
   /// Appends the end of a generated null check that <see cref="AppendNullCheckPrefix"/> started.
   /// A reference type operand gets <c>ReferenceEquals</c>, a <c>Nullable&lt;T&gt;</c> operand gets <c>HasValue</c>,
   /// and any other operand keeps the pattern.
   /// </summary>
   public static StringBuilder AppendNullCheckSuffix(this StringBuilder sb, bool isReferenceType, bool isNullableStruct, bool negate = false)
   {
      if (isReferenceType)
         return sb.Append(", null)");

      if (isNullableStruct)
         return sb.Append(".HasValue");

      return sb.Append(negate ? " is not null" : " is null");
   }

   /// <summary>
   /// Appends a user-declared identifier (a member name, key member name, or parameter name). The name is
   /// prefixed with <c>@</c> when it is a C# reserved keyword, because Roslyn symbol names never carry the
   /// <c>@</c> escape and a bare keyword identifier such as <c>default</c> or <c>class</c> does not compile.
   /// Contextual keywords (for example <c>value</c>) are valid as bare identifiers and are therefore left
   /// unescaped to avoid needless churn.
   /// </summary>
   public static StringBuilder AppendIdentifier(
      this StringBuilder sb,
      string name)
   {
      if (Microsoft.CodeAnalysis.CSharp.SyntaxFacts.GetKeywordKind(name) != Microsoft.CodeAnalysis.CSharp.SyntaxKind.None)
         sb.Append('@');

      return sb.Append(name);
   }

   /// <summary>
   /// Renders the user-declared additional trailing parameters of <c>ValidateFactoryArguments</c> onto the
   /// generated defining declaration, synthesizing the default value (<c>= null</c> for reference types,
   /// <c>= default</c> for value types). Each parameter is prefixed with <paramref name="separator"/>; the
   /// fixed prefix is never empty, so a leading separator is always valid. Pass the same separator the
   /// surrounding declaration uses for its parameters (single-line <c>", "</c> vs. multi-line).
   /// </summary>
   public static StringBuilder RenderValidateFactoryAdditionalParameters(
      this StringBuilder sb,
      ImmutableArray<ValidateFactoryArgumentsAdditionalParameter> parameters,
      string separator = ", ")
   {
      for (var i = 0; i < parameters.Length; i++)
      {
         var parameter = parameters[i];

         sb.Append(separator).Append(parameter.TypeFullyQualifiedWithNullability).Append(' ')
           .AppendEscaped(parameter.Name).Append(parameter.IsReferenceType ? " = null" : " = default");
      }

      return sb;
   }

   /// <summary>
   /// Renders the user-declared additional trailing parameters of <c>ValidateFactoryArguments</c> as
   /// <b>required</b> parameter declarations (no synthesized default value), for the generated
   /// <c>ValidateCore</c>/<c>{Create}Core</c> building-block methods. The first parameter is prefixed with
   /// <paramref name="firstSeparator"/> (the caller-controlled boundary to whatever precedes the extras;
   /// it may be comma-less when no member/key prefix precedes them, e.g. a memberless complex value object).
   /// Parameters 2..N are prefixed with <paramref name="separator"/>, which must carry the inter-element
   /// comma so the commas between extras are never dropped.
   /// </summary>
   public static StringBuilder RenderValidateFactoryAdditionalParametersAsRequiredParameters(
      this StringBuilder sb,
      ImmutableArray<ValidateFactoryArgumentsAdditionalParameter> parameters,
      string firstSeparator = ", ",
      string separator = ", ")
   {
      for (var i = 0; i < parameters.Length; i++)
      {
         var parameter = parameters[i];

         sb.Append(i == 0 ? firstSeparator : separator).Append(parameter.TypeFullyQualifiedWithNullability).Append(' ')
           .AppendEscaped(parameter.Name);
      }

      return sb;
   }

   /// <summary>
   /// Renders the user-declared additional trailing parameters of <c>ValidateFactoryArguments</c> as
   /// call arguments (escaped names only), for forwarding the real values into the hook from the
   /// generated <c>ValidateCore</c> method. The first argument is prefixed with <paramref name="firstSeparator"/>
   /// (caller-controlled, may be comma-less when nothing precedes the extras); arguments 2..N use
   /// <paramref name="separator"/>, which must carry the inter-element comma.
   /// </summary>
   public static StringBuilder RenderValidateFactoryAdditionalParametersAsArguments(
      this StringBuilder sb,
      ImmutableArray<ValidateFactoryArgumentsAdditionalParameter> parameters,
      string firstSeparator = ", ",
      string separator = ", ")
   {
      for (var i = 0; i < parameters.Length; i++)
      {
         sb.Append(i == 0 ? firstSeparator : separator).AppendEscaped(parameters[i].Name);
      }

      return sb;
   }

   /// <summary>
   /// Renders one <c>default</c> call argument per user-declared additional trailing parameter of
   /// <c>ValidateFactoryArguments</c>. Used by the public <c>Validate</c> method, which has no access to
   /// the user-supplied values and therefore forwards the defaults into the generated <c>ValidateCore</c>
   /// building block. The first argument is prefixed with <paramref name="firstSeparator"/> (caller-controlled,
   /// may be comma-less when nothing precedes the extras); arguments 2..N use <paramref name="separator"/>,
   /// which must carry the inter-element comma.
   /// </summary>
   public static StringBuilder RenderValidateFactoryAdditionalParametersAsDefaultArguments(
      this StringBuilder sb,
      ImmutableArray<ValidateFactoryArgumentsAdditionalParameter> parameters,
      string firstSeparator = ", ",
      string separator = ", ")
   {
      for (var i = 0; i < parameters.Length; i++)
      {
         sb.Append(i == 0 ? firstSeparator : separator).Append("default");
      }

      return sb;
   }

   public static StringBuilder AppendEscaped(
      this StringBuilder sb,
      ArgumentName argName)
   {
      return sb.Append("@").AppendArgumentName(argName);
   }

   public static StringBuilder AppendArgumentName(
      this StringBuilder sb,
      ArgumentName argName)
   {
      var name = argName.Name;

      if (argName.RenderAsIs)
      {
         sb.Append(name);
         return sb;
      }

      if (name.Length == 0)
         return sb;

      var index = 0;

      // Handle leading underscores:
      // - If the name starts with '_' and is followed by a letter, drop all leading underscores.
      // - Otherwise, keep underscores (e.g., "_", "__", or "__1").
      if (name[0] == '_')
      {
         var j = 0;

         while (j < name.Length && name[j] == '_')
         {
            j++;
         }

         if (j < name.Length && Char.IsLetter(name[j]))
         {
            // Drop underscores if immediately followed by a letter
            index = j;
         }
         else
         {
            // Keep underscores as-is and continue processing after them
            sb.Append(name, 0, j);
            index = j;
         }
      }

      // Keep other non-letter prefixes (e.g., digits, '$') verbatim.
      while (index < name.Length && !Char.IsLetter(name[index]))
      {
         sb.Append(name[index]);
         index++;
      }

      // No letters found, we're done.
      if (index >= name.Length)
         return sb;

      // If the first letter is already lowercase, append the remainder as-is.
      if (Char.IsLower(name[index]))
      {
         sb.Append(name, index, name.Length - index);
         return sb;
      }

      // Lowercase with look-ahead to preserve the last uppercase before a lowercase (acronyms).
      // Detect initial consecutive uppercase run starting at 'index'.
      var runEnd = index;

      while (runEnd < name.Length && char.IsUpper(name[runEnd]))
      {
         runEnd++;
      }

      var runLen = runEnd - index;

      if (runLen == 1)
      {
         // Single uppercase followed by non-uppercase -> just lowercase the first letter.
         sb.Append(char.ToLowerInvariant(name[index]));
      }
      else
      {
         // Multi-letter uppercase run.
         var nextIsLower = runEnd < name.Length && char.IsLower(name[runEnd]);

         // Lowercase the first letter.
         sb.Append(char.ToLowerInvariant(name[index]));

         // Lowercase subsequent uppercase letters only while the next char is also uppercase.
         var endExclusive = nextIsLower ? runEnd - 1 : runEnd;

         for (var i2 = index + 1; i2 < endExclusive; i2++)
         {
            sb.Append(char.ToLowerInvariant(name[i2]));
         }

         // Preserve the last uppercase letter that precedes a lowercase (e.g., URLValue -> urlValue).
         if (nextIsLower)
         {
            sb.Append(name[runEnd - 1]);
         }
      }

      // Append the remainder.
      if (runEnd < name.Length)
         sb.Append(name, runEnd, name.Length - runEnd);

      return sb;
   }

   /// <summary>
   /// Indicates whether <paramref name="argName"/> renders to <paramref name="identifier"/>, ignoring case.
   /// The identifier is the one that <see cref="AppendArgumentName"/> emits (without the <c>@</c> escape prefix).
   /// Used to detect collisions between per-item/member parameters and the fixed generated parameters (for
   /// example the <c>item</c> out-parameter or the <c>provider</c> parameter).
   /// </summary>
   /// <remarks>
   /// The rendered name is appended to <paramref name="sb"/>, compared in place and then removed again, so no
   /// intermediate string is allocated. The caller sees <paramref name="sb"/> unchanged.
   /// </remarks>
   public static bool RendersToIdentifier(
      this StringBuilder sb,
      ArgumentName argName,
      string identifier)
   {
      var startIndex = sb.Length;

      sb.AppendArgumentName(argName);

      var isMatch = sb.Length - startIndex == identifier.Length;

      for (var i = 0; isMatch && i < identifier.Length; i++)
      {
         isMatch = Char.ToLowerInvariant(sb[startIndex + i]) == Char.ToLowerInvariant(identifier[i]);
      }

      sb.Length = startIndex;

      return isMatch;
   }

   /// <summary>
   /// Returns the identifier that <see cref="AppendArgumentName"/> emits for <paramref name="argName"/>, without
   /// the <c>@</c> escape prefix. Used to collect the rendered per-item/member parameter names that a fixed
   /// generated parameter must avoid.
   /// </summary>
   public static string RenderArgumentName(ArgumentName argName)
   {
      var sb = new StringBuilder();
      sb.AppendArgumentName(argName);

      return sb.ToString();
   }

   /// <summary>
   /// Returns <paramref name="preferredName"/> if it does not appear in <paramref name="takenNames"/>; otherwise
   /// appends the smallest positive integer suffix that avoids every taken name. Keeps a fixed generated
   /// parameter (for example the Switch/Map <c>default</c> callback or the state parameter) from colliding with a
   /// per-item/member parameter whose name renders to the same identifier.
   /// </summary>
   public static string MakeNonCollidingParameterName(string preferredName, ISet<string> takenNames)
   {
      if (!takenNames.Contains(preferredName))
         return preferredName;

      for (var i = 1; ; i++)
      {
         var candidate = preferredName + i.ToString(CultureInfo.InvariantCulture);

         if (!takenNames.Contains(candidate))
            return candidate;
      }
   }

   /// <summary>
   /// Returns <paramref name="preferredName"/> when no taken name renders to it. Otherwise falls back to
   /// <paramref name="alternativeName"/>, and appends the smallest integer suffix when that alternative is taken
   /// as well (a type with both an <c>Obj</c> and a <c>ResultObj</c> member).
   /// </summary>
   public static string GetNonCollidingName(
      ISet<string> takenNames,
      string preferredName,
      string alternativeName)
   {
      if (!takenNames.Contains(preferredName))
         return preferredName;

      return MakeNonCollidingParameterName(alternativeName, takenNames);
   }

   public static StringBuilder AppendBackingFieldName(
      this StringBuilder sb,
      BackingFieldName fieldName)
   {
      var name = fieldName.Name;
      var start = sb.Length;

      if (string.IsNullOrEmpty(name))
      {
         // nothing to append
      }
      else if (name.Length == 1)
      {
         if (name[0] == '_')
         {
            sb.Append(name);
         }
         else
         {
            sb.Append('_').Append(char.ToLowerInvariant(name[0]));
         }
      }
      else
      {
         // Determine leading underscores to preserve (do not add more),
         // but ensure at least one underscore if none exist.
         var underscoreCount = 0;

         while (underscoreCount < name.Length && name[underscoreCount] == '_')
         {
            underscoreCount++;
         }

         if (underscoreCount > 0)
         {
            sb.Append(name, 0, underscoreCount);
         }
         else
         {
            sb.Append('_');
         }

         var remainderIndex = underscoreCount;

         if (remainderIndex >= name.Length)
         {
            // only underscores -> prefix already appended
         }
         else
         {
            // If the remainder starts with non-letter (e.g., digit), keep non-letter prefix,
            // then camelize the first letter segment after that.
            if (!char.IsLetter(name[remainderIndex]))
            {
               // Find first letter
               var index = remainderIndex;

               while (index < name.Length && !char.IsLetter(name[index]))
               {
                  index++;
               }

               if (index == name.Length)
               {
                  // No letters at all -> keep as-is
                  sb.Append(name, remainderIndex, name.Length - remainderIndex);
               }
               else
               {
                  // Append non-letter prefix as-is
                  sb.Append(name, remainderIndex, index - remainderIndex);
                  // Camelize the letter part
                  AppendCamelize(sb, name, index, name.Length - index);
               }
            }
            else
            {
               // Starts with a letter -> camelize the entire remainder
               AppendCamelize(sb, name, remainderIndex, name.Length - remainderIndex);
            }
         }
      }

      // Special case: if the rendered backing field name equals the PropertyName exactly,
      // then prefix the result with an additional underscore to avoid collision.
      var propName = fieldName.PropertyName;
      var writtenLength = sb.Length - start;

      if (propName.Length == writtenLength)
      {
         var equals = true;

         for (var i = 0; i < writtenLength; i++)
         {
            if (sb[start + i] != propName[i])
            {
               equals = false;
               break;
            }
         }

         if (equals)
         {
            sb.Insert(start, "_");
         }
      }

      return sb;

      // Helper that camelizes a string segment starting at a letter, with acronym handling,
      // and appends the result to the provided StringBuilder.
      static void AppendCamelize(StringBuilder sb, string s, int startIndex, int length)
      {
         if (length <= 0)
            return;

         var character = s[startIndex];

         // If first is not a letter, keep as-is
         if (!char.IsLetter(character))
         {
            sb.Append(s, startIndex, length);
            return;
         }

         if (length == 1)
         {
            sb.Append(char.ToLowerInvariant(character));
            return;
         }

         // If second is lowercase -> PascalCase -> lower only first char
         if (char.IsLower(s[startIndex + 1]))
         {
            sb.Append(char.ToLowerInvariant(character));
            sb.Append(s, startIndex + 1, length - 1);
            return;
         }

         // Compute length of initial uppercase run
         var run = 1;
         var end = startIndex + length;

         var i = startIndex + 1;

         while (i < end && char.IsUpper(s[i]))
         {
            run++;
            i++;
         }

         if (run == length)
         {
            // Entire segment is uppercase -> lowercase all
            for (var j = startIndex; j < end; j++)
            {
               sb.Append(char.ToLowerInvariant(s[j]));
            }

            return;
         }

         // Multi-letter uppercase run with a following non-uppercase character.
         // Apply look-ahead rule: lowercase first letter, then lowercase subsequent
         // uppercase letters only while the next character is also uppercase.
         var nextIsLower = run < length && char.IsLower(s[startIndex + run]);

         // Lowercase the first letter.
         sb.Append(char.ToLowerInvariant(s[startIndex]));

         if (run > 1)
         {
            var endExclusive = nextIsLower ? startIndex + run - 1 : startIndex + run;

            for (var j = startIndex + 1; j < endExclusive; j++)
            {
               sb.Append(char.ToLowerInvariant(s[j]));
            }

            // Preserve the last uppercase letter of the run if followed by a lowercase (e.g., URLValue -> urlValue).
            if (nextIsLower)
               sb.Append(s[startIndex + run - 1]);
         }

         // Append the remainder of the segment.
         if (run < length)
         {
            sb.Append(s, startIndex + run, length - run);
         }
      }
   }

   public static StringBuilder AppendCast(
      this StringBuilder sb,
      ITypeFullyQualified type,
      bool condition = true)
   {
      if (condition)
         sb.Append("(").AppendTypeFullyQualified(type).Append(")");

      return sb;
   }

   public static StringBuilder AppendMemberTypeForXmlComment<T>(
      this StringBuilder sb,
      T member,
      (string Text, string? Separator)? suffix = null)
      where T : IMemberState
   {
      return sb.AppendTypeForXmlComment(member.TypeFullyQualified,
                                        member.IsTypeParameter,
                                        suffix);
   }

   public static StringBuilder AppendTypeForXmlComment(
      this StringBuilder sb,
      ITypeInformation type,
      (string Text, string? Separator)? suffix = null)
   {
      return sb.AppendTypeForXmlComment(type.ContainingTypes.IsDefaultOrEmpty ? type.TypeMinimallyQualified : type.TypeFullyQualified,
                                        false,
                                        suffix);
   }

   public static StringBuilder AppendTypeFullyQualifiedForXmlComment<T>(
      this StringBuilder sb,
      T type,
      (string Text, string? Separator)? suffix = null)
      where T : ITypeFullyQualified
   {
      return sb.AppendTypeForXmlComment(type.TypeFullyQualified, false, suffix);
   }

   private static StringBuilder AppendTypeForXmlComment(
      this StringBuilder sb,
      string qualifiedTypeName,
      bool isGenericTypeParameter,
      (string Text, string? Separator)? suffix)
   {
      if (isGenericTypeParameter)
      {
         sb.Append("<typeparamref name=\"").Append(qualifiedTypeName).Append("\"/>");
         return sb;
      }

      var hasProblematicCharsForXmlDocs = qualifiedTypeName.IndexOfAny(['<', '[', '?', '(']) > -1;

      if (hasProblematicCharsForXmlDocs)
      {
         sb.Append("<c>").Append(qualifiedTypeName.Replace("<", "&lt;").Replace(">", "&gt;"));
      }
      else
      {
         sb.Append(@"<see cref=""").Append(qualifiedTypeName);
      }

      if (suffix is not null)
         sb.Append(suffix.Value.Separator).Append(suffix.Value.Text);

      return sb.Append(hasProblematicCharsForXmlDocs ? "</c>" : @"""/>");
   }

   public static StringBuilder AppendTypeMinimallyQualified(
      this StringBuilder sb,
      ITypeMinimallyQualified type)
   {
      return sb.Append(type.TypeMinimallyQualified);
   }

   public static StringBuilder AppendTypeFullyQualified<T>(
      this StringBuilder sb,
      T type)
      where T : ITypeFullyQualified
   {
      return sb.Append(type.TypeFullyQualified);
   }

   public static StringBuilder AppendTypeFullyQualifiedWithoutGenerics<T>(
      this StringBuilder sb,
      T type,
      ImmutableArray<ContainingTypeState> containingTypes)
      where T : INamespaceAndName
   {
      sb.Append("global::");

      if (!ReferenceEquals(type.Namespace, null))
      {
         sb.Append(type.Namespace).Append('.');
      }

      foreach (var containingType in containingTypes)
      {
         sb.Append(containingType.Name);

         if (!containingType.GenericParameters.IsDefaultOrEmpty)
         {
            sb.Append('<');

            for (var i = 1; i < containingType.GenericParameters.Length; i++)
               sb.Append(',');

            sb.Append('>');
         }

         sb.Append('.');
      }

      return sb.Append(type.Name);
   }

   public static StringBuilder AppendTypeFullyQualified(
      this StringBuilder sb,
      ITypeInformationWithNullability type,
      bool nullable)
   {
      return nullable
                ? sb.AppendTypeFullyQualifiedNullable(type)
                : sb.AppendTypeFullyQualified(type);
   }

   public static StringBuilder AppendTypeFullyQualifiedWithoutNullAnnotation(
      this StringBuilder sb,
      ITypeInformationWithNullability type)
   {
      sb.AppendTypeFullyQualified(type);

      if (type.NullableAnnotation == NullableAnnotation.Annotated && (type.IsReferenceType || type is { IsTypeParameter: true, IsValueType: false }))
         sb.Length -= 1;

      return sb;
   }

   public static StringBuilder AppendTypeFullyQualifiedNullAnnotated(
      this StringBuilder sb,
      ITypeInformationWithNullability type)
   {
      sb.AppendTypeFullyQualified(type);

      if ((type.IsReferenceType || type is { IsTypeParameter: true, IsValueType: false }) && type.NullableAnnotation != NullableAnnotation.Annotated)
         sb.Append("?");

      return sb;
   }

   public static StringBuilder AppendTypeFullyQualifiedNullable(
      this StringBuilder sb,
      ITypeInformationWithNullability type)
   {
      sb.Append(type.TypeFullyQualified);

      if ((type.IsReferenceType && type.NullableAnnotation != NullableAnnotation.Annotated) || type is { IsReferenceType: false, IsNullableStruct: false })
         sb.Append("?");

      return sb;
   }

   public static StringBuilder RenderContainingTypesStart(
      this StringBuilder sb,
      ImmutableArray<ContainingTypeState> containingTypes)
   {
      for (var i = 0; i < containingTypes.Length; i++)
      {
         var containingType = containingTypes[i];
         var typeKind = containingType.IsUnionDeclaration
                           ? Constants.Keywords.UNION + " "
                           : containingType.IsInterface
                              ? "interface "
                              : containingType.IsRecord
                                 ? containingType.IsReferenceType ? "record " : "record struct "
                                 : containingType.IsReferenceType ? "class " : "struct ";

         sb.Append("\npartial ").Append(typeKind).Append(containingType.Name).AppendGenericTypeParameters(containingType).Append("\n{");
      }

      return sb;
   }

   public static StringBuilder RenderContainingTypesEnd(
      this StringBuilder sb,
      ImmutableArray<ContainingTypeState> containingTypes)
   {
      for (var i = 0; i < containingTypes.Length; i++)
      {
         sb.Append("\n}");
      }

      return sb;
   }

   public static StringBuilder AppendRefKindParameterPrefix(
      this StringBuilder sb,
      RefKind refKind)
   {
      var kind = refKind switch
      {
         RefKind.Out => "out ",
         RefKind.Ref => "ref ",
         RefKind.In => "in ",
         RefKind.RefReadOnlyParameter => "ref readonly ",
         _ => null
      };

      return sb.Append(kind);
   }

   public static StringBuilder AppendRefKindArgumentPrefix(
      this StringBuilder sb,
      RefKind refKind)
   {
      var kind = refKind switch
      {
         RefKind.Out => "out ",
         RefKind.Ref => "ref ",
         RefKind.In => "in ",
         RefKind.RefReadOnlyParameter => "in ",
         _ => null
      };

      return sb.Append(kind);
   }

   public static StringBuilder AppendDelegateType(
      this StringBuilder sb,
      DelegateMethodState method)
   {
      if (method.NeedsCustomDelegate())
      {
         return !ReferenceEquals(method.DelegateName, null)
                   ? sb.Append(method.DelegateName)
                   : sb.Append(method.MethodName).Append("Delegate");
      }

      // Use standard delegates if no reference parameters
      var isFunc = !ReferenceEquals(method.ReturnType, null);

      if (isFunc)
      {
         sb.Append("global::System.Func");
      }
      else
      {
         sb.Append("global::System.Action");
      }

      if (method.Parameters.Length == 0)
      {
         return isFunc
                   ? sb.Append("<").Append(method.ReturnType).Append(">")
                   : sb;
      }

      sb.Append("<");

      for (var i = 0; i < method.Parameters.Length; i++)
      {
         if (i > 0)
            sb.Append(", ");

         sb.Append(method.Parameters[i].Type);
      }

      if (isFunc)
         sb.Append(", ").Append(method.ReturnType);

      return sb.Append(">");
   }

   public static StringBuilder AppendGenericTypeParameters<T>(
      this StringBuilder sb,
      T type,
      bool constructOpenGeneric = false)
      where T : IHasGenerics
   {
      if (type.GenericParameters.IsDefaultOrEmpty)
         return sb;

      sb.Append("<");

      for (var i = 0; i < type.GenericParameters.Length; i++)
      {
         if (i > 0)
            sb.Append(constructOpenGeneric ? "," : ", ");

         if (!constructOpenGeneric)
            sb.Append(type.GenericParameters[i].Name);
      }

      return sb.Append(">");
   }

   public static StringBuilder AppendGenericConstraints(
      this StringBuilder sb,
      IHasGenerics type,
      string prefix)
   {
      if (type.GenericParameters.IsDefaultOrEmpty)
         return sb;

      for (var i = 0; i < type.GenericParameters.Length; i++)
      {
         var parameter = type.GenericParameters[i];

         if (parameter.Constraints.IsDefaultOrEmpty)
            continue;

         sb.Append("\n").Append(prefix).Append("where ").Append(parameter.Name).Append(" : ").AppendGenericConstraints(parameter.Constraints);
      }

      return sb;
   }

   public static StringBuilder AppendGenericConstraints(
      this StringBuilder sb,
      ImmutableArray<string> constraints)
   {
      if (constraints.IsDefaultOrEmpty)
         return sb;

      for (var i = 0; i < constraints.Length; i++)
      {
         if (i > 0)
            sb.Append(", ");

         sb.Append(constraints[i]);
      }

      return sb;
   }

   public static StringBuilder AppendTypeKind<T>(
      this StringBuilder sb,
      T type)
      where T : ITypeKindInformation
   {
      if (type.IsReferenceType)
      {
         sb.Append(type.IsRecord ? "record" : "class");
      }
      else
      {
         sb.Append(type.IsRecord ? "record struct" : "struct");
      }

      return sb;
   }
}
