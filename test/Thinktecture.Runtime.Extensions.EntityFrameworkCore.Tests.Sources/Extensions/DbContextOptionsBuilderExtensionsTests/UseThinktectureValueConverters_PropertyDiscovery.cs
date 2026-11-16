using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Thinktecture.Runtime.Tests.TestEnums;

namespace Thinktecture.Runtime.Tests.Extensions.DbContextOptionsBuilderExtensionsTests;

// The library adds a property of a Smart Enum or Value Object type to the model only when Entity Framework Core
// would discover a property of that shape by convention. These tests pin that rule on every supported version of
// Entity Framework Core.
// ReSharper disable InconsistentNaming
public class UseThinktectureValueConverters_PropertyDiscovery
{
   private static readonly string[] _expectedProperties =
   [
      nameof(EntityWithPropertyShapes.GetInit),
      nameof(EntityWithPropertyShapes.GetPrivateSet),
      nameof(EntityWithPropertyShapes.GetSet),
      nameof(DerivedEntityWithPropertyShapes.HidesPropertyWithSetter),
      nameof(EntityWithPropertyShapes.Id),
      nameof(DerivedEntityWithPropertyShapes.SetterInBaseType)
   ];

   [Fact]
   public void Should_add_only_properties_that_ef_core_discovers_by_convention_when_registered_on_options()
   {
      var options = new DbContextOptionsBuilder<PropertyShapesDbContext>()
                    .UseSqlite("DataSource=:memory:")
                    .EnableServiceProviderCaching(false)
                    .UseThinktectureValueConverters()
                    .Options;

      using var ctx = new PropertyShapesDbContext(options, addValueConvertersOnModel: false);

      GetPropertyNames(ctx).Should().Equal(_expectedProperties);
   }

   [Fact]
   public void Should_add_only_properties_that_ef_core_discovers_by_convention_when_registered_on_model_builder()
   {
      var options = new DbContextOptionsBuilder<PropertyShapesDbContext>()
                    .UseSqlite("DataSource=:memory:")
                    .EnableServiceProviderCaching(false)
                    .Options;

      using var ctx = new PropertyShapesDbContext(options, addValueConvertersOnModel: true);

      GetPropertyNames(ctx).Should().Equal(_expectedProperties);
   }

   private static string[] GetPropertyNames(DbContext ctx)
   {
      return ctx.Model.FindEntityType(typeof(DerivedEntityWithPropertyShapes))
                .GetProperties()
                .Where(p => !p.IsShadowProperty())
                .Select(p => p.Name)
                .Order(StringComparer.Ordinal)
                .ToArray();
   }

   public class PropertyShapesDbContext(
      DbContextOptions<PropertyShapesDbContext> options,
      bool addValueConvertersOnModel)
      : DbContext(options)
   {
      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
         base.OnModelCreating(modelBuilder);

         modelBuilder.Entity<DerivedEntityWithPropertyShapes>().HasBaseType((Type)null);

         if (addValueConvertersOnModel)
            modelBuilder.AddThinktectureValueConverters();
      }
   }

   public class EntityWithPropertyShapes
   {
      private SmartEnum_StringBased _value = SmartEnum_StringBased.Item1;

      public Guid Id { get; set; }

      // Discovered: a public getter and a setter of any accessibility.
      public SmartEnum_StringBased GetSet { get; set; }
      public SmartEnum_StringBased GetPrivateSet { get; private set; }
      public SmartEnum_StringBased GetInit { get; init; }
      public virtual SmartEnum_StringBased SetterInBaseType { get; set; }
      public SmartEnum_StringBased HidesPropertyWithSetter { get; set; }

      // Not discovered.
      public SmartEnum_StringBased GetOnly { get; } = SmartEnum_StringBased.Item1;
      public SmartEnum_StringBased Computed => _value;
      public SmartEnum_StringBased SetOnly { set => _value = value; }
      public static SmartEnum_StringBased Static { get; set; }
      public SmartEnum_StringBased this[int index] { get => _value; set => _value = value; }
      public SmartEnum_StringBased PrivateGet { private get; set; }
      internal SmartEnum_StringBased Internal { get; set; }
   }

   public class DerivedEntityWithPropertyShapes : EntityWithPropertyShapes
   {
      // Discovered: the setter is in the base type.
      public override SmartEnum_StringBased SetterInBaseType => SmartEnum_StringBased.Item2;

      // Discovered: a property without a setter that hides a base property with a setter.
      public new SmartEnum_StringBased HidesPropertyWithSetter => SmartEnum_StringBased.Item2;
   }
}
