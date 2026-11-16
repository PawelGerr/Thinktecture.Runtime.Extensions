using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace Thinktecture.Runtime.Tests.EntityFrameworkCore;

// The library calls the internal method "IsCandidateProperty" of Entity Framework Core by reflection
// (PropertyInfoExtensions in EntityFrameworkCore.Sources). Entity Framework Core 11 and later declare the method in
// "EntityFrameworkMemberInfoExtensions", older versions in "PropertyInfoExtensions". When this test fails after an update
// of Entity Framework Core, the method was moved or changed. A move in a later major version needs a new constant in the
// project file of that version and a new #if branch in PropertyInfoExtensions.
public class InternalEntityFrameworkCoreApiTests
{
   [Fact]
   public void Should_find_IsCandidateProperty_in_the_type_of_this_ef_core_version_when_looked_up_by_reflection()
   {
      var efAssembly = typeof(DbContext).Assembly;
      var typeName = efAssembly.GetName().Version.Major >= 11
                        ? "System.Reflection.EntityFrameworkMemberInfoExtensions"
                        : "System.Reflection.PropertyInfoExtensions";

      var method = efAssembly.GetType(typeName, false)
                             ?.GetMethod("IsCandidateProperty", BindingFlags.Static | BindingFlags.Public, [typeof(MemberInfo), typeof(bool), typeof(bool)]);

      method.Should().NotBeNull();
      method.ReturnType.Should().Be(typeof(bool));
   }
}
