using Microsoft.CodeAnalysis.CSharp;
using Thinktecture.CodeAnalysis.RegularUnions;

namespace Thinktecture.Runtime.Tests.CodeAnalysis.RegularUnionSyntaxTreeSummaryTests;

public class Create
{
   [Theory]
   [InlineData("U")]
   [InlineData("N.U")]
   [InlineData("global::N.U")]
   [InlineData("U<T>")]
   [InlineData("A::U")]
   public void Should_use_rightmost_identifier_of_base_type(string baseText)
   {
      var summary = CreateSummary($$"""
                                    namespace N
                                    {
                                       public class C<T> : {{baseText}}
                                       {
                                       }
                                    }
                                    """);

      summary.Classes.Should().ContainSingle().Which.BaseName.Should().Be("U");
   }

   [Fact]
   public void Should_use_base_name_of_primary_constructor_base()
   {
      var summary = CreateSummary("""
                                  namespace N
                                  {
                                     public record C(int X) : U(X);
                                  }
                                  """);

      summary.Classes.Should().ContainSingle().Which.BaseName.Should().Be("U");
   }

   [Fact]
   public void Should_use_only_first_base_list_entry()
   {
      var summary = CreateSummary("""
                                  namespace N
                                  {
                                     public class C : U, IFirst, ISecond;
                                  }
                                  """);

      summary.Classes.Should().ContainSingle().Which.BaseName.Should().Be("U");
   }

   [Fact]
   public void Should_build_metadata_name_with_file_scoped_namespace()
   {
      var summary = CreateSummary("""
                                  namespace N.M;

                                  public class C : U;
                                  """);

      var cls = summary.Classes.Should().ContainSingle().Subject;
      cls.MetadataName.Should().Be("N.M.C");
      cls.Name.Should().Be("C");
   }

   [Fact]
   public void Should_build_metadata_name_with_nested_block_namespaces()
   {
      var summary = CreateSummary("""
                                  namespace N
                                  {
                                     namespace M.O
                                     {
                                        public class C : U;
                                     }
                                  }
                                  """);

      summary.Classes.Should().ContainSingle().Which.MetadataName.Should().Be("N.M.O.C");
   }

   [Fact]
   public void Should_build_metadata_name_without_namespace()
   {
      var summary = CreateSummary("""
                                  public class C : U;
                                  """);

      summary.Classes.Should().ContainSingle().Which.MetadataName.Should().Be("C");
   }

   [Fact]
   public void Should_build_metadata_name_of_class_nested_in_two_types()
   {
      var summary = CreateSummary("""
                                  namespace N
                                  {
                                     public class Outer
                                     {
                                        public struct Mid
                                        {
                                           public class C : U;
                                        }
                                     }
                                  }
                                  """);

      var cls = summary.Classes.Should().ContainSingle().Subject;
      cls.MetadataName.Should().Be("N.Outer+Mid+C");
      cls.Name.Should().Be("C");
   }

   [Fact]
   public void Should_build_metadata_name_of_generic_types()
   {
      var summary = CreateSummary("""
                                  namespace N
                                  {
                                     public class Outer<T>
                                     {
                                        public class C<T1, T2> : U;
                                     }
                                  }
                                  """);

      var cls = summary.Classes.Should().ContainSingle().Subject;
      cls.MetadataName.Should().Be("N.Outer`1+C`2");
      cls.Name.Should().Be("C");
   }

   [Fact]
   public void Should_not_create_entries_for_classes_without_base_list_and_for_non_classes()
   {
      var summary = CreateSummary("""
                                  namespace N
                                  {
                                     public class WithoutBaseList;
                                     public struct Struct : IU;
                                     public interface Interface : IU;
                                     public record struct RecordStruct(int X) : IU;
                                  }
                                  """);

      summary.Classes.Should().BeEmpty();
   }

   [Fact]
   public void Should_create_entries_for_record_class()
   {
      var summary = CreateSummary("""
                                  namespace N
                                  {
                                     public record class C(int X) : U;
                                  }
                                  """);

      summary.Classes.Should().ContainSingle().Which.MetadataName.Should().Be("N.C");
   }

   [Fact]
   public void Should_mark_file_local_class_with_position_of_identifier()
   {
      var source = """
                   namespace N
                   {
                      file class C : U;
                   }
                   """;
      var summary = CreateSummary(source);

      var cls = summary.Classes.Should().ContainSingle().Subject;
      cls.IsFileLocal.Should().BeTrue();
      cls.SpanStart.Should().Be(source.IndexOf("C :", System.StringComparison.Ordinal));
   }

   [Fact]
   public void Should_mark_class_nested_in_file_local_type()
   {
      var source = """
                   namespace N
                   {
                      file class Outer
                      {
                         public class C : U;
                      }
                   }
                   """;
      var summary = CreateSummary(source);

      var cls = summary.Classes.Should().ContainSingle().Subject;
      cls.MetadataName.Should().Be("N.Outer+C");
      cls.IsFileLocal.Should().BeTrue();
      cls.SpanStart.Should().Be(source.IndexOf("C :", System.StringComparison.Ordinal));
   }

   [Fact]
   public void Should_not_mark_class_that_is_not_file_local()
   {
      var summary = CreateSummary("""
                                  namespace N
                                  {
                                     public class C : U;
                                  }
                                  """);

      var cls = summary.Classes.Should().ContainSingle().Subject;
      cls.IsFileLocal.Should().BeFalse();
      cls.SpanStart.Should().Be(-1);
   }

   [Fact]
   public void Should_collect_alias_of_compilation_unit()
   {
      var summary = CreateSummary("""
                                  using A = N.U;
                                  """);

      summary.Aliases.Should().Equal(new RegularUnionSyntaxTreeAlias("A", "U"));
   }

   [Fact]
   public void Should_collect_global_alias()
   {
      var summary = CreateSummary("""
                                  global using A = N.U;
                                  """);

      summary.Aliases.Should().Equal(new RegularUnionSyntaxTreeAlias("A", "U"));
   }

   [Fact]
   public void Should_collect_alias_inside_namespace()
   {
      var summary = CreateSummary("""
                                  namespace M
                                  {
                                     using A = N.U;
                                  }
                                  """);

      summary.Aliases.Should().Equal(new RegularUnionSyntaxTreeAlias("A", "U"));
   }

   [Fact]
   public void Should_not_collect_using_without_alias()
   {
      var summary = CreateSummary("""
                                  using N;
                                  using static N.U;
                                  """);

      summary.Aliases.Should().BeEmpty();
   }

   [Fact]
   public void Should_be_equal_when_trees_differ_only_in_method_body()
   {
      var first = CreateSummary("""
                                namespace N
                                {
                                   public class C : U
                                   {
                                      public void M() { var x = 1; }
                                   }
                                }
                                """);
      var second = CreateSummary("""
                                 namespace N
                                 {
                                    public class C : U
                                    {
                                       public void M() { var x = 42; var y = x + 1; }
                                    }
                                 }
                                 """);

      first.Should().Be(second);
      first.GetHashCode().Should().Be(second.GetHashCode());
   }

   [Fact]
   public void Should_keep_file_path_of_tree()
   {
      CreateSummary("public class C : U;").FilePath.Should().Be("File.cs");
   }

   private static RegularUnionSyntaxTreeSummary CreateSummary(string source)
   {
      var tree = CSharpSyntaxTree.ParseText(source, path: "File.cs");

      return RegularUnionSyntaxTreeSummary.Create(tree, TestContext.Current.CancellationToken);
   }
}
