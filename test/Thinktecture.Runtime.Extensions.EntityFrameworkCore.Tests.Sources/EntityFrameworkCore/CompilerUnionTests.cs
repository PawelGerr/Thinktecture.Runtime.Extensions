#if NET11_0_OR_GREATER
using System;
using System.Globalization;
using System.Linq;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Thinktecture.Runtime.Tests.EntityFrameworkCore;

// An ad hoc union with the union attribute of .NET 11 is a union type for Entity Framework Core 11.
// Entity Framework Core 11 rejects a property of a union type that has no value converter.
// The attribute exists in .NET 11 only, therefore these tests run in the test project for Entity Framework Core 11 only.
// ReSharper disable InconsistentNaming
public partial class CompilerUnionTests
{
   public enum RegistrationLevel
   {
      None,
      DbContextOptionsBuilder,
      ModelBuilder,
      EntityTypeBuilder,
      PropertyBuilder
   }

   [Theory]
   [InlineData(RegistrationLevel.DbContextOptionsBuilder)]
   [InlineData(RegistrationLevel.ModelBuilder)]
   [InlineData(RegistrationLevel.EntityTypeBuilder)]
   [InlineData(RegistrationLevel.PropertyBuilder)]
   public void Should_persist_and_retrieve_ad_hoc_union_with_compiler_union_attribute(RegistrationLevel level)
   {
      using var connection = new SqliteConnection("DataSource=:memory:");
      connection.Open();

      var optionsBuilder = new DbContextOptionsBuilder<CompilerUnionDbContext>()
                           .UseSqlite(connection)
                           .EnableServiceProviderCaching(false);

      if (level == RegistrationLevel.DbContextOptionsBuilder)
         optionsBuilder.UseThinktectureValueConverters();

      using var ctx = new CompilerUnionDbContext(optionsBuilder.Options, level);
      ctx.Database.EnsureCreated();

      ctx.Add(new EntityWithCompilerUnion { Id = 1, StructUnion = 42, ClassUnion = "text" });
      ctx.SaveChanges();
      ctx.ChangeTracker.Clear();

      var loaded = ctx.Set<EntityWithCompilerUnion>().Single();

      loaded.StructUnion.Should().Be((CompilerStructUnion)42);
      loaded.ClassUnion.Should().Be((CompilerClassUnion)"text");
   }

   [Fact]
   public void Should_be_rejected_by_ef_core_when_ad_hoc_union_with_compiler_union_attribute_has_no_value_converter()
   {
      var options = new DbContextOptionsBuilder<CompilerUnionDbContext>()
                    .UseSqlite("DataSource=:memory:")
                    .EnableServiceProviderCaching(false)
                    .Options;

      using var ctx = new CompilerUnionDbContext(options, RegistrationLevel.None);

      FluentActions.Invoking(() => ctx.Model)
                   .Should().Throw<InvalidOperationException>()
                   .WithMessage("*union types are not supported*");
   }

   public class CompilerUnionDbContext(
      DbContextOptions<CompilerUnionDbContext> options,
      RegistrationLevel level)
      : DbContext(options)
   {
      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
         base.OnModelCreating(modelBuilder);

         modelBuilder.Entity<EntityWithCompilerUnion>(builder =>
         {
            builder.Property(e => e.Id).ValueGeneratedNever();

            if (level == RegistrationLevel.PropertyBuilder)
            {
               builder.Property(e => e.StructUnion).HasThinktectureValueConverter();
               builder.Property(e => e.ClassUnion).HasThinktectureValueConverter();
            }

            if (level == RegistrationLevel.EntityTypeBuilder)
               builder.AddThinktectureValueConverters();
         });

         if (level == RegistrationLevel.ModelBuilder)
            modelBuilder.AddThinktectureValueConverters();
      }
   }

   public class EntityWithCompilerUnion
   {
      public int Id { get; set; }
      public CompilerStructUnion StructUnion { get; set; }
      public CompilerClassUnion ClassUnion { get; set; }
   }

   [AdHocUnion<int, string>]
   [System.Runtime.CompilerServices.Union]
   [ObjectFactory<string>(UseWithEntityFramework = true)]
   public partial struct CompilerStructUnion
   {
      public static ValidationError Validate(string value, IFormatProvider provider, out CompilerStructUnion item)
      {
         item = Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : value;
         return null;
      }

      public string ToValue()
      {
         return Switch(int32: static i => i.ToString(CultureInfo.InvariantCulture), @string: static s => s);
      }
   }

   [AdHocUnion<int, string>]
   [System.Runtime.CompilerServices.Union]
   [ObjectFactory<string>(UseWithEntityFramework = true)]
   public partial class CompilerClassUnion
   {
      public static ValidationError Validate(string value, IFormatProvider provider, out CompilerClassUnion item)
      {
         item = Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : value;
         return null;
      }

      public string ToValue()
      {
         return Switch(int32: static i => i.ToString(CultureInfo.InvariantCulture), @string: static s => s);
      }
   }
}
#endif
