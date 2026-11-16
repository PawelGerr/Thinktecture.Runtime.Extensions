using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace Thinktecture;

internal static class PropertyInfoExtensions
{
   // Entity Framework Core 11 and later declare the internal method in "EntityFrameworkMemberInfoExtensions", older versions in "PropertyInfoExtensions".
   // Both types exist in every version, therefore only the method lookup shows whether the name is correct.
#if USE_ENTITY_FRAMEWORK_MEMBER_INFO_EXTENSIONS
   private const string _EF_EXTENSION_TYPE_NAME = "System.Reflection.EntityFrameworkMemberInfoExtensions";
#else
   private const string _EF_EXTENSION_TYPE_NAME = "System.Reflection.PropertyInfoExtensions";
#endif
   private const string _EF_IS_CANDIDATE_PROPERTY = "IsCandidateProperty";

   private static Func<MemberInfo, bool, bool, bool>? _isCandidateProperty;

   /// <summary>
   /// Determines whether Entity Framework Core would discover the property by convention.
   /// Calls the internal EF Core method <c>IsCandidateProperty(memberInfo, needsWrite: true, publicOnly: true)</c>,
   /// so that the rule is the rule of the loaded EF Core version.
   /// </summary>
   /// <exception cref="InvalidOperationException">Entity Framework Core does not have the internal method with the expected name and signature.</exception>
   public static bool IsCandidateProperty(this PropertyInfo propertyInfo)
   {
      // A second thread may find the method a second time. Both delegates call the same method.
      return (_isCandidateProperty ??= FindIsCandidateProperty())(propertyInfo, true, true);
   }

   private static Func<MemberInfo, bool, bool, bool> FindIsCandidateProperty()
   {
      var efAssembly = typeof(DbContext).Assembly;
      var method = efAssembly.GetType(_EF_EXTENSION_TYPE_NAME, false)
                             ?.GetMethod(_EF_IS_CANDIDATE_PROPERTY, BindingFlags.Static | BindingFlags.Public, [typeof(MemberInfo), typeof(bool), typeof(bool)]);

      if (ReferenceEquals(method, null) || method.ReturnType != typeof(bool))
      {
         var efAssemblyName = efAssembly.GetName();

         throw new InvalidOperationException($"The internal method 'bool {_EF_EXTENSION_TYPE_NAME}.{_EF_IS_CANDIDATE_PROPERTY}(MemberInfo, bool, bool)' of Entity Framework Core was not found in the assembly '{efAssemblyName.Name}' with the version {efAssemblyName.Version}. Thinktecture.Runtime.Extensions calls this method to add the same properties to the model that Entity Framework Core discovers by convention. Use the package 'Thinktecture.Runtime.Extensions.EntityFrameworkCore<major version>' that matches the major version of Entity Framework Core. If the versions match, Entity Framework Core has moved or changed the method, and this package needs an update.");
      }

      return method.CreateDelegate<Func<MemberInfo, bool, bool, bool>>();
   }
}
