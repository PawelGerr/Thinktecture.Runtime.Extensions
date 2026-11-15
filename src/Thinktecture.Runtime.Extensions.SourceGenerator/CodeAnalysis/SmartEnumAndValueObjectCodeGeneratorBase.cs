using System.Text;

namespace Thinktecture.CodeAnalysis;

public abstract class SmartEnumAndValueObjectCodeGeneratorBase : CodeGeneratorBase
{
   protected static void GenerateKeyMember(StringBuilder sb, KeyMemberState keyMember, bool isEnum)
   {
      sb.Append(@"

      /// <summary>
      /// The identifier of this ").Append(isEnum ? "item" : "object").Append(@".
      /// </summary>
      ").Append(GENERATED_CODE_ATTRIBUTE);

      sb.Append(@"
      ").RenderAccessModifier(keyMember.AccessModifier).Append(" ").Append(keyMember.Kind == MemberKind.Field ? "readonly " : null).AppendTypeFullyQualified(keyMember).Append(" ").AppendIdentifier(keyMember.Name).Append(keyMember.Kind == MemberKind.Property ? " { get; }" : ";");
   }

   protected static void GenerateKeyMemberEqualityComparison(StringBuilder sb, KeyMemberState keyMember, string? keyMemberEqualityComparerAccessor)
   {
      sb.Append(@"
         return ");

      if (!ReferenceEquals(keyMemberEqualityComparerAccessor, null))
      {
         sb.Append(keyMemberEqualityComparerAccessor).Append(".EqualityComparer.Equals(this.").AppendIdentifier(keyMember.Name).Append(", other.").AppendIdentifier(keyMember.Name).Append(");");
      }
      else if (keyMember.IsString())
      {
         sb.Append("global::System.StringComparer.OrdinalIgnoreCase.Equals(this.").AppendIdentifier(keyMember.Name).Append(", other.").AppendIdentifier(keyMember.Name).Append(");");
      }
      else
      {
         if (keyMember.MayBeNull())
            sb.AppendNullCheckPrefix(keyMember.IsReferenceType, keyMember.IsNullableStruct).Append("this.").AppendIdentifier(keyMember.Name).AppendNullCheckSuffix(keyMember.IsReferenceType, keyMember.IsNullableStruct)
              .Append(" ? ").AppendNullCheckPrefix(keyMember.IsReferenceType, keyMember.IsNullableStruct).Append("other.").AppendIdentifier(keyMember.Name).AppendNullCheckSuffix(keyMember.IsReferenceType, keyMember.IsNullableStruct)
              .Append(" : ");

         sb.Append("this.").AppendIdentifier(keyMember.Name).Append(".Equals(other.").AppendIdentifier(keyMember.Name).Append(");");
      }
   }
}
