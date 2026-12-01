using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Thinktecture.CodeAnalysis;

#nullable enable

namespace Thinktecture.Runtime.Tests.CodeAnalysis.TypedMemberStateFactoryProviderTests;

public class GetFactoryOrNull : CompilationTestBase
{
   [Fact]
   public void Should_return_null_when_compilation_has_error_type_for_System_Object()
   {
      // Create a compilation with no references, so System.Object will be an error type
      var source = "public class C { }";
      var syntaxTree = CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken);

      var compilation = CSharpCompilation.Create(
         "TestAssembly",
         [syntaxTree],
         references: [], // No references means System.Object will be TypeKind.Error
         new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

      var objSymbol = compilation.GetSpecialType(SpecialType.System_Object);
      objSymbol.TypeKind.Should().Be(TypeKind.Error, "because compilation has no references");

      var factory = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation);

      factory.Should().BeNull("because System.Object is an error type");
   }

   [Fact]
   public void Should_return_factory_for_valid_compilation()
   {
      var source = """
         namespace N
         {
            public class C
            {
               public int Value { get; }
            }
         }
         """;

      var compilation = CreateCompilation(source);
      var objSymbol = compilation.GetSpecialType(SpecialType.System_Object);
      objSymbol.TypeKind.Should().NotBe(TypeKind.Error, "because compilation has proper references");

      var factory = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation);

      factory.Should().NotBeNull("because compilation is valid");
   }

   [Theory]
   [InlineData(9)]
   [InlineData(10)]
   [InlineData(11)]
   public void Should_return_same_factory_instance_for_same_compilation(int dotnetVersion)
   {
      var source = """
         namespace N
         {
            public class C { }
         }
         """;

      var compilation = CreateCompilation(source, dotnetVersion);

      var factory1 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation);
      var factory2 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation);

      factory1.Should().NotBeNull();
      factory2.Should().NotBeNull();
      factory1.Should().BeSameAs(factory2, "because factory should be cached for the same .NET version");
   }

   [Theory]
   [InlineData(9)]
   [InlineData(10)]
   [InlineData(11)]
   public void Should_return_same_factory_instance_for_different_compilations_with_same_dotnet_version(int dotnetVersion)
   {
      var source1 = """
         namespace N1
         {
            public class C1 { }
         }
         """;

      var source2 = """
         namespace N2
         {
            public class C2 { }
         }
         """;

      var compilation1 = CreateCompilation(source1, dotnetVersion, "Assembly1");
      var compilation2 = CreateCompilation(source2, dotnetVersion, "Assembly2");

      var obj1 = compilation1.GetSpecialType(SpecialType.System_Object);
      var obj2 = compilation2.GetSpecialType(SpecialType.System_Object);

      var version1 = obj1.ContainingAssembly?.Identity.Version.Major ?? 0;
      var version2 = obj2.ContainingAssembly?.Identity.Version.Major ?? 0;

      version1.Should().Be(version2, "because both compilations use the same runtime");

      var factory1 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation1);
      var factory2 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation2);

      factory1.Should().NotBeNull();
      factory2.Should().NotBeNull();
      factory1.Should().BeSameAs(factory2, "because both compilations have the same .NET version");
   }

   [Fact]
   public void Should_handle_compilation_without_version_information()
   {
      var source = "public class C { }";
      var syntaxTree = CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken);

      // A minimal reference that has System.Object: the reference assembly "System.Runtime.dll"
      var coreRef = TestReferenceAssemblies.Framework.OfType<PortableExecutableReference>().Single(r => Path.GetFileName(r.FilePath) == "System.Runtime.dll");

      var compilation = CSharpCompilation.Create(
         "TestAssembly",
         [syntaxTree],
         references: [coreRef],
         new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

      var objSymbol = compilation.GetSpecialType(SpecialType.System_Object);
      objSymbol.TypeKind.Should().NotBe(TypeKind.Error);

      var factory = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation);

      factory.Should().NotBeNull("because compilation has valid System.Object");
   }

   [Fact]
   public void Should_return_one_factory_per_dotnet_version_when_version_is_not_9_10_or_11()
   {
      var compilation1 = CreateCompilationWithOwnCoreLibrary(98, "Assembly1");
      var compilation2 = CreateCompilationWithOwnCoreLibrary(98, "Assembly2");
      var compilationOfOtherVersion = CreateCompilationWithOwnCoreLibrary(99, "Assembly3");

      var factory1 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation1);
      var factory2 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation2);
      var factoryOfOtherVersion = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilationOfOtherVersion);

      factory1.Should().NotBeNull();
      TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation1).Should().BeSameAs(factory1, "because the dictionary keeps the factory of a version");
      factory2.Should().BeSameAs(factory1, "because both compilations have the same .NET version");
      factoryOfOtherVersion.Should().NotBeNull();
      factoryOfOtherVersion.Should().NotBeSameAs(factory1, "because the dictionary has one factory per .NET version");

      foreach (var dotnetVersion in new[] { 9, 10, 11 })
      {
         TypedMemberStateFactoryProvider.GetFactoryOrNull(CreateCompilation("", dotnetVersion))
                                        .Should().NotBeSameAs(factory1, "because .NET 9, .NET 10 and .NET 11 have their own factories");
      }
   }

   [Theory]
   [InlineData(9)]
   [InlineData(10)]
   [InlineData(11)]
   public async Task Should_return_same_factory_instance_when_called_concurrently(int dotnetVersion)
   {
      var source = """
         namespace N
         {
            public class C { }
         }
         """;

      var compilation = CreateCompilation(source, dotnetVersion);

      // Call GetFactoryOrNull concurrently from multiple threads
      var tasks = Enumerable.Range(0, 10)
                            .Select(_ => Task.Run(() => TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation)))
                            .ToList();

      var factories = await Task.WhenAll(tasks);

      factories.Should().AllSatisfy(f => f.Should().NotBeNull());

      var firstFactory = factories[0]!;
      factories.Should().AllSatisfy(f =>
                                       f.Should().BeSameAs(firstFactory, "because all concurrent calls should return the same cached instance"));
   }

   [Fact]
   public async Task Should_return_same_factory_for_different_compilations_with_same_version_when_called_concurrently()
   {
      // Create multiple compilations concurrently
      var compilations = Enumerable.Range(0, 10)
                                   .Select(i => CreateCompilation($"namespace N{i} {{ public class C{i} {{ }} }}", assemblyName: $"Assembly{i}"))
                                   .ToList();

      // Call GetFactoryOrNull concurrently for all compilations
      var tasks = compilations
                  .Select(c => Task.Run(() => TypedMemberStateFactoryProvider.GetFactoryOrNull(c)))
                  .ToList();

      var factories = await Task.WhenAll(tasks);

      factories.Should().AllSatisfy(f => f.Should().NotBeNull());

      var firstFactory = factories[0]!;
      factories.Should().AllSatisfy(f =>
                                       f.Should().BeSameAs(firstFactory, "because all compilations have the same .NET version"));
   }

   [Fact]
   public void Should_handle_empty_source_compilation()
   {
      var source = ""; // Empty source
      var compilation = CreateCompilation(source);

      var objSymbol = compilation.GetSpecialType(SpecialType.System_Object);
      objSymbol.TypeKind.Should().NotBe(TypeKind.Error, "because references are still present");

      var factory = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation);

      factory.Should().NotBeNull("because compilation still has valid System.Object");
   }

   [Fact]
   public void Should_handle_compilation_with_syntax_errors()
   {
      var source = """
         namespace N
         {
            public class C
            {
               invalid code
            }
         }
         """;

      var compilation = CreateCompilation(source, expectedCompilerErrors:
      [
         "; expected",
         "The type or namespace name 'invalid' could not be found (are you missing a using directive or an assembly reference?)"
      ]);

      var objSymbol = compilation.GetSpecialType(SpecialType.System_Object);
      objSymbol.TypeKind.Should().NotBe(TypeKind.Error, "because System.Object is still valid despite syntax errors");

      var factory = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation);

      factory.Should().NotBeNull("because System.Object is valid");
   }

   [Fact]
   public void Multiple_calls_should_use_cached_factory_not_recreate()
   {
      var source = """
         namespace N
         {
            public class C { }
         }
         """;

      var compilation = CreateCompilation(source);

      var factories = new List<TypedMemberStateFactory?>();

      // Call multiple times
      for (int i = 0; i < 100; i++)
      {
         factories.Add(TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation));
      }

      factories.Should().AllSatisfy(f => f.Should().NotBeNull());

      var firstFactory = factories[0]!;
      factories.Should().AllSatisfy(f =>
                                       f.Should().BeSameAs(firstFactory, "because factory should be retrieved from cache, not recreated"));
   }

   [Fact]
   public void Should_handle_compilation_with_different_assembly_name()
   {
      var source = """
         namespace N
         {
            public class C { }
         }
         """;

      var compilation1 = CreateCompilation(source, assemblyName: "MyAssembly1");
      var compilation2 = CreateCompilation(source, assemblyName: "MyAssembly2");

      var factory1 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation1);
      var factory2 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation2);

      factory1.Should().NotBeNull();
      factory2.Should().NotBeNull();
      factory1.Should().BeSameAs(factory2, "because assembly name doesn't affect .NET version");
   }

   [Fact]
   public void Should_handle_compilation_with_different_compilation_options()
   {
      var source = """
         namespace N
         {
            public class C { }
         }
         """;

      var compilation1 = CreateCompilation(source, allowUnsafe: false);
      var compilation2 = CreateCompilation(source, allowUnsafe: true);

      var factory1 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation1);
      var factory2 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation2);

      factory1.Should().NotBeNull();
      factory2.Should().NotBeNull();
      factory1.Should().BeSameAs(factory2, "because compilation options don't affect .NET version");
   }

   [Fact]
   public void Should_handle_compilation_with_different_nullable_context()
   {
      var source = """
         namespace N
         {
            public class C { }
         }
         """;

      var compilation1 = CreateCompilation(source, nullableContextOptions: NullableContextOptions.Enable);
      var compilation2 = CreateCompilation(source, nullableContextOptions: NullableContextOptions.Disable);

      var factory1 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation1);
      var factory2 = TypedMemberStateFactoryProvider.GetFactoryOrNull(compilation2);

      factory1.Should().NotBeNull();
      factory2.Should().NotBeNull();
      factory1.Should().BeSameAs(factory2, "because nullable context doesn't affect .NET version");
   }

   /// <summary>
   /// A compilation without references that declares <c>System.Object</c> itself, so that the provider reads the version of the compilation's own assembly.
   /// The test projects have the reference assemblies of .NET 9, .NET 10 and .NET 11 only, and the provider keeps the factory of every other version in a dictionary.
   /// Pass a major version that no real reference set has, because the provider keeps the first factory of a version for the whole test process.
   /// </summary>
   private static CSharpCompilation CreateCompilationWithOwnCoreLibrary(int majorVersion, string assemblyName)
   {
      var source = $$"""
         [assembly: System.Reflection.AssemblyVersion("{{majorVersion}}.0.0.0")]

         namespace System
         {
            public class Object { }
            public abstract class ValueType { }
            public abstract class Attribute { }
            public class String { }
            public struct Void { }
         }

         namespace System.Reflection
         {
            public sealed class AssemblyVersionAttribute : Attribute
            {
               public AssemblyVersionAttribute(string version) { }
            }
         }
         """;

      var compilation = CSharpCompilation.Create(
         assemblyName,
         [CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken)],
         references: [],
         new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

      compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
      compilation.GetSpecialType(SpecialType.System_Object).ContainingAssembly.Identity.Version.Major.Should().Be(majorVersion);

      return compilation;
   }

   /// <summary>
   /// A compilation that references the reference assemblies of the given .NET version.
   /// The provider keeps the factory of .NET 9, of .NET 10 and of .NET 11 each in its own field and the factories of all other versions in a dictionary.
   /// </summary>
   private CSharpCompilation CreateCompilation(string source, int dotnetVersion, string assemblyName = "TestAssembly")
   {
      var compilation = dotnetVersion is 10 or 11
                           ? CSharpCompilation.Create(assemblyName,
                                                      [CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken)],
                                                      dotnetVersion == 10 ? TestReferenceAssemblies.FrameworkNet100 : TestReferenceAssemblies.FrameworkNet110,
                                                      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
                           : CreateCompilation(source, assemblyName: assemblyName);

      compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
      compilation.GetSpecialType(SpecialType.System_Object).ContainingAssembly.Identity.Version.Major.Should().Be(dotnetVersion);

      return compilation;
   }
}
