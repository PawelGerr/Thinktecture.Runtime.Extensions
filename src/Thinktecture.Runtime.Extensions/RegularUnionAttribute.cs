namespace Thinktecture;

/// <summary>
/// Marks a type as a regular (inheritance-based) discriminated union.
/// </summary>
/// <seealso cref="AdHocUnionAttribute{T1, T2}">Attribute for ad hoc unions.</seealso>
/// <seealso cref="AdHocUnionAttribute">Non-generic attribute for ad hoc unions.</seealso>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RegularUnionAttribute : Attribute
{
   /// <summary>
   /// Indication whether and how the generator should generate the methods <c>Switch</c>.
   /// </summary>
   public SwitchMapMethodsGeneration SwitchMethods { get; set; }

   /// <summary>
   /// Indication whether and how the generator should generate the methods <c>Map</c>.
   /// </summary>
   public SwitchMapMethodsGeneration MapMethods { get; set; }

   /// <summary>
   /// Indication whether and how the generator should generate the conversion operators from value to union type.
   /// Default is <see cref="ConversionOperatorsGeneration.Implicit"/>.
   /// </summary>
   public ConversionOperatorsGeneration ConversionFromValue { get; set; }

   /// <summary>
   /// The name of the "state" parameter used in <c>Switch</c> and <c>Map</c> methods.
   /// Default is <c>state</c>.
   /// </summary>
   public string? SwitchMapStateParameterName { get; set; }

   /// <summary>
   /// Controls how parameter names are generated in Switch/Map methods for nested Regular Union types.
   /// Default is <see cref="NestedUnionParameterNameGeneration.Default"/>, which includes intermediate type names.
   /// With <see cref="NestedUnionParameterNameGeneration.Default"/>, the name is built from the containing types of the case and the name of the case.
   /// When the case is nested in the union, the containing types of the union and the union itself are left out. A case <c>Result.Failure.NotFound</c> of the union <c>Result</c> gets <c>failureNotFound</c>,
   /// and a case <c>Errors.NotFound</c> of a closed union that is not nested in the union gets <c>errorsNotFound</c>. The namespace is never part of the name.
   /// </summary>
   /// <example>
   /// <code>
   /// [RegularUnion(NestedUnionParameterNames = NestedUnionParameterNameGeneration.Simple)]
   /// public partial class ApiResponse
   /// {
   ///    public sealed class Success : ApiResponse;
   ///
   ///    public abstract partial class Failure : ApiResponse
   ///    {
   ///       private Failure() {}
   ///
   ///       public sealed class NotFound : Failure;      // Parameter: notFound (Simple)
   ///       public sealed class Unauthorized : Failure;  // Parameter: unauthorized (Simple)
   ///       // With Default: failureNotFound, failureUnauthorized
   ///    }
   /// }
   /// </code>
   /// </example>
   public NestedUnionParameterNameGeneration NestedUnionParameterNames { get; set; }

   /// <summary>
   /// Initializes a new instance of <see cref="RegularUnionAttribute"/>.
   /// </summary>
   public RegularUnionAttribute()
   {
      ConversionFromValue = ConversionOperatorsGeneration.Implicit;
   }
}
