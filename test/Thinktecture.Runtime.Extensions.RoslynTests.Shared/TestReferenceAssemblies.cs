using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

// ReSharper disable once CheckNamespace
namespace Thinktecture;

/// <summary>
/// The framework references of every in-memory test compilation: the reference assemblies of .NET 9,
/// the minimum target framework of the runtime library. They are the same on every test target framework,
/// so that a test has the same result on net9.0, net10.0 and net11.0. A test compilation must not reference
/// the assemblies of the test host, because their content depends on the target framework of the test run:
/// .NET 11 ships <c>IsClosedTypeAttribute</c> and the support types of a <c>union</c>.
/// </summary>
public static class TestReferenceAssemblies
{
   /// <summary>
   /// The reference assemblies for the test harnesses of <c>Microsoft.CodeAnalysis.Testing</c>.
   /// The project file downloads the package of each version that this class names (target
   /// <c>DownloadReferenceAssembliesOfTestCompilations</c>). The restore puts the packages into the global
   /// packages folder, so that a test run needs no network.
   /// </summary>
   public static ReferenceAssemblies Net90 { get; } = new("net9.0", new PackageIdentity("Microsoft.NETCore.App.Ref", "9.0.0"), Path.Combine("ref", "net9.0"));

   private static readonly ReferenceAssemblies _net100 = new("net10.0", new PackageIdentity("Microsoft.NETCore.App.Ref", "10.0.0"), Path.Combine("ref", "net10.0"));
   private static readonly ReferenceAssemblies _net110 = new("net11.0", new PackageIdentity("Microsoft.NETCore.App.Ref", "11.0.0"), Path.Combine("ref", "net11.0"));

   private static readonly Lazy<ImmutableArray<MetadataReference>> _framework = new(() => Resolve(Net90));
   private static readonly Lazy<ImmutableArray<MetadataReference>> _frameworkNet100 = new(() => Resolve(_net100));
   private static readonly Lazy<ImmutableArray<MetadataReference>> _frameworkNet110 = new(() => Resolve(_net110));

   private static readonly Lazy<FrozenSet<string>> _frameworkAssemblyNames = new(
      () => _framework.Value.OfType<PortableExecutableReference>()
                      .Select(r => Path.GetFileNameWithoutExtension(r.FilePath))
                      .ToFrozenSet(StringComparer.OrdinalIgnoreCase));

   /// <summary>
   /// The reference assemblies of .NET 9.
   /// </summary>
   public static ImmutableArray<MetadataReference> Framework => _framework.Value;

   /// <summary>
   /// The reference assemblies of .NET 10. Use them only for a test whose subject depends on the major version of the
   /// framework of the compilation, for example the factory that <c>TypedMemberStateFactoryProvider</c>
   /// keeps for .NET 10. Every other test uses <see cref="Framework"/>.
   /// </summary>
   public static ImmutableArray<MetadataReference> FrameworkNet100 => _frameworkNet100.Value;

   /// <summary>
   /// The reference assemblies of .NET 11. Use them only for a test whose subject depends on the major version of the
   /// framework of the compilation, for example the factory that <c>TypedMemberStateFactoryProvider</c>
   /// keeps for .NET 11. Every other test uses <see cref="Framework"/>.
   /// </summary>
   public static ImmutableArray<MetadataReference> FrameworkNet110 => _frameworkNet110.Value;

   /// <summary>
   /// The reference assemblies of .NET 9 and the given assemblies without the assemblies of the framework.
   /// </summary>
   public static IEnumerable<MetadataReference> With(IEnumerable<Assembly> assemblies)
   {
      return Framework.Concat(WithoutFramework(assemblies));
   }

   /// <summary>
   /// The reference assemblies of .NET 9 and the given references. A reference to an assembly file of the
   /// framework is skipped, because <see cref="Framework"/> contains its reference assembly already.
   /// </summary>
   public static IEnumerable<MetadataReference> With(IEnumerable<MetadataReference> references)
   {
      return Framework.Concat(references.Where(r => r is not PortableExecutableReference { FilePath: { } path }
                                                    || !IsFrameworkAssembly(Path.GetFileNameWithoutExtension(path))));
   }

   /// <summary>
   /// References to the given assemblies. An assembly of the framework is skipped, because
   /// <see cref="Framework"/> and <see cref="Net90"/> contain its reference assembly already.
   /// </summary>
   public static IEnumerable<MetadataReference> WithoutFramework(IEnumerable<Assembly> assemblies)
   {
      return assemblies.Where(a => !a.IsDynamic && !IsFrameworkAssembly(a.GetName().Name))
                       .Distinct()
                       .Select(a => (MetadataReference)MetadataReference.CreateFromFile(a.Location));
   }

   // Task.Run keeps the resolution away from the synchronization context of the calling test.
   private static ImmutableArray<MetadataReference> Resolve(ReferenceAssemblies referenceAssemblies)
   {
      return Task.Run(() => referenceAssemblies.ResolveAsync(LanguageNames.CSharp, CancellationToken.None)).GetAwaiter().GetResult();
   }

   // "System.Private.*" are implementation assemblies of the test host. The reference assemblies have no assembly with such a name.
   private static bool IsFrameworkAssembly(string assemblyName)
   {
      return assemblyName.StartsWith("System.Private.", StringComparison.Ordinal) || _frameworkAssemblyNames.Value.Contains(assemblyName);
   }
}
