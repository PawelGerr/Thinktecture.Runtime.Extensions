using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Thinktecture.Runtime.Tests.Extensions.DbContextOptionsBuilderExtensionsTests;

// ReSharper disable InconsistentNaming
public partial class UseThinktectureValueConverters_CollectionTypeWithObjectFactory
{
   // A type with an object factory can be a collection itself. Entity Framework Core maps such a property as a
   // primitive collection by convention, so the property has an element type. The value converter of the object
   // factory must win over the element type, otherwise the column holds a JSON array instead of the factory value.
   [Fact]
   public void Should_use_object_factory_converter_when_type_is_a_collection_itself()
   {
      using var connection = new SqliteConnection("DataSource=:memory:");
      connection.Open();

      var options = new DbContextOptionsBuilder<TagListDbContext>()
                    .UseSqlite(connection)
                    .EnableServiceProviderCaching(false)
                    .UseThinktectureValueConverters()
                    .Options;

      using var ctx = new TagListDbContext(options);
      ctx.Database.EnsureCreated();

      ctx.Add(new EntityWithTagList { Id = 1, Tags = ["a", "b"] });
      ctx.SaveChanges();
      ctx.ChangeTracker.Clear();

      using var command = connection.CreateCommand();
      command.CommandText = "SELECT Tags FROM EntitiesWithTagList";
      command.ExecuteScalar().Should().Be("a,b");

      ctx.Set<EntityWithTagList>().Single().Tags.Should().Equal("a", "b");
   }

   // EF Core 8 cannot track an explicitly configured primitive collection whose CLR type derives from List<string> (InvalidCastException in the snapshot, also without this library).
#if !NO_DERIVED_PRIMITIVE_COLLECTION_SUPPORT
   // A property that the user configured explicitly as a primitive collection stays a primitive collection.
   // The column then holds a JSON array, and the value converter of the object factory is not used.
   [Fact]
   public void Should_keep_primitive_collection_when_collection_type_with_object_factory_is_configured_explicitly()
   {
      using var connection = new SqliteConnection("DataSource=:memory:");
      connection.Open();

      var options = new DbContextOptionsBuilder<PrimitiveCollectionTagListDbContext>()
                    .UseSqlite(connection)
                    .EnableServiceProviderCaching(false)
                    .UseThinktectureValueConverters()
                    .Options;

      using var ctx = new PrimitiveCollectionTagListDbContext(options);
      ctx.Database.EnsureCreated();

      ctx.Add(new EntityWithTagList { Id = 1, Tags = ["a", "b"] });
      ctx.SaveChanges();
      ctx.ChangeTracker.Clear();

      using var command = connection.CreateCommand();
      command.CommandText = "SELECT Tags FROM EntitiesWithTagList";
      command.ExecuteScalar().Should().Be("[\"a\",\"b\"]");

      ctx.Set<EntityWithTagList>().Single().Tags.Should().Equal("a", "b");
   }
#endif

   public class TagListDbContext(DbContextOptions<TagListDbContext> options) : DbContext(options)
   {
      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
         base.OnModelCreating(modelBuilder);

         modelBuilder.Entity<EntityWithTagList>(builder =>
         {
            builder.ToTable("EntitiesWithTagList");
            builder.Property(e => e.Id).ValueGeneratedNever();
         });
      }
   }

#if !NO_DERIVED_PRIMITIVE_COLLECTION_SUPPORT
   public class PrimitiveCollectionTagListDbContext(DbContextOptions<PrimitiveCollectionTagListDbContext> options) : DbContext(options)
   {
      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
         base.OnModelCreating(modelBuilder);

         modelBuilder.Entity<EntityWithTagList>(builder =>
         {
            builder.ToTable("EntitiesWithTagList");
            builder.Property(e => e.Id).ValueGeneratedNever();
            builder.PrimitiveCollection(e => e.Tags);
         });
      }
   }
#endif

   public class EntityWithTagList
   {
      public int Id { get; set; }
      public TagList Tags { get; set; }
   }

   [ObjectFactory<string>(UseWithEntityFramework = true)]
   public partial class TagList : List<string>
   {
      public static ValidationError Validate(string value, IFormatProvider provider, out TagList item)
      {
         item = [];
         item.AddRange(value.Split(','));

         return null;
      }

      public string ToValue()
      {
         return String.Join(",", this);
      }
   }
}
