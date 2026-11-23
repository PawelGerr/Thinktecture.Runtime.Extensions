using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using NSubstitute;
using Swashbuckle.AspNetCore.SwaggerGen;
using Thinktecture.Runtime.Tests.Swashbuckle.Helpers;
using Thinktecture.Swashbuckle;

namespace Thinktecture.Runtime.Tests.Swashbuckle;

public abstract partial class ThinktectureSchemaFilterTests : IAsyncLifetime
{
   private readonly ITestOutputHelper _testOutputHelper;

   private WebApplication? _app;
   private WebApplication App => _app ??= CreateApp();

   private SmartEnumSchemaFilter _smartEnumFilter = SmartEnumSchemaFilter.Default;
   private SmartEnumSchemaExtension _smartEnumExtension = SmartEnumSchemaExtension.None;
   private RequiredMemberEvaluator _requiredMemberEvaluator = RequiredMemberEvaluator.Default;
   private bool _nonNullableReferenceTypesAsRequired;
   private bool _useOneOfForPolymorphism;
   private bool _useStringEnumConverter;
   private bool _keepOrphanedKeyTypeSchemas;
   private bool _addSwaggerGenNewtonsoftSupport;
   private bool _buildDataContractResolverFromSchemaGeneratorOptions;
   private Type? _controllerType;

   protected ThinktectureSchemaFilterTests(ITestOutputHelper testOutputHelper)
   {
      _testOutputHelper = testOutputHelper;
   }

   private WebApplication CreateApp()
   {
      var appBuilder = WebApplication.CreateBuilder();
      appBuilder.Services
                .AddSingleton(Substitute.For<IHostLifetime>())
                .AddSingleton<IServer, TestServer>()
                .AddLogging(builder => builder.AddXUnit(_testOutputHelper))
                .AddEndpointsApiExplorer()
                .AddSwaggerGen(options =>
                {
                   options.SwaggerDoc("test", new OpenApiInfo { Title = "Test API", Version = "v1" });
                   options.TagActionsBy(_ => ["Tests"]);
                   options.SupportNonNullableReferenceTypes();
                   options.UseAllOfToExtendReferenceSchemas();

                   if (_nonNullableReferenceTypesAsRequired)
                      options.NonNullableReferenceTypesAsRequired();

                   if (_useOneOfForPolymorphism)
                      options.UseOneOfForPolymorphism();
                })
                .AddThinktectureOpenApiFilters(filterOptions =>
                {
                   filterOptions.SmartEnumSchemaFilter = _smartEnumFilter;
                   filterOptions.SmartEnumSchemaExtension = _smartEnumExtension;
                   filterOptions.RequiredMemberEvaluator = _requiredMemberEvaluator;

                   if (_keepOrphanedKeyTypeSchemas)
                      filterOptions.RemoveOrphanedKeyTypeSchemas = false;
                });

      if (_addSwaggerGenNewtonsoftSupport)
      {
         // Replaces Swashbuckle's ISerializerDataContractResolver with the Newtonsoft.Json-based one for the whole
         // host, which is what ThinktectureSchemaFilter.IsNewtonsoftDataContractResolverRegistered detects.
         appBuilder.Services.AddSwaggerGenNewtonsoftSupport();
      }

      if (_buildDataContractResolverFromSchemaGeneratorOptions)
      {
         // Mirrors the registrations of Swashbuckle 10.3+: both the default (singleton) and the Newtonsoft.Json-based
         // (transient) ISerializerDataContractResolver depend on SchemaGeneratorOptions, which in turn are configured
         // from SwaggerGenOptions.
         // A re-entrant resolution throws, because the real recursion never terminates: the StackGuard of
         // Microsoft.Extensions.DependencyInjection moves deep resolutions to new threads, so the test would hang.
         var isResolving = false;
         var useNewtonsoft = _addSwaggerGenNewtonsoftSupport;

         appBuilder.Services.Replace(ServiceDescriptor.Describe(typeof(ISerializerDataContractResolver), serviceProvider =>
         {
            if (isResolving)
               throw new InvalidOperationException("ISerializerDataContractResolver is resolved recursively.");

            isResolving = true;

            try
            {
               _ = serviceProvider.GetRequiredService<IOptions<SchemaGeneratorOptions>>().Value;
            }
            finally
            {
               isResolving = false;
            }

            return useNewtonsoft
                      ? new global::Swashbuckle.AspNetCore.Newtonsoft.NewtonsoftDataContractResolver(new Newtonsoft.Json.JsonSerializerSettings())
                      : new JsonSerializerDataContractResolver(new System.Text.Json.JsonSerializerOptions());
         }, useNewtonsoft ? ServiceLifetime.Transient : ServiceLifetime.Singleton));
      }

      if (_useStringEnumConverter)
      {
         // Swashbuckle 10.3+ reads the MVC JSON options only if MVC is registered, and the Minimal API (Http.Json) options otherwise.
         // Thinktecture's JsonSerializerOptionsResolver uses the same order, so the converter is registered in the options that the app under test reads.
         if (ReferenceEquals(_controllerType, null))
         {
            appBuilder.Services.ConfigureHttpJsonOptions(
               jsonOptions => jsonOptions.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
         }
         else
         {
            appBuilder.Services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(
               jsonOptions => jsonOptions.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
         }
      }

      if (!ReferenceEquals(_controllerType, null))
      {
         appBuilder.Services.AddMvc(options =>
                   {
                      options.OutputFormatters.RemoveType<StringOutputFormatter>();
                      options.OutputFormatters.RemoveType<StreamOutputFormatter>();

                      var inputMediaTypes = options.InputFormatters.OfType<SystemTextJsonInputFormatter>().Single().SupportedMediaTypes;
                      RemoveUnnecessaryContentTypes(inputMediaTypes);

                      var outputMediaTypes = options.OutputFormatters.OfType<SystemTextJsonOutputFormatter>().Single().SupportedMediaTypes;
                      RemoveUnnecessaryContentTypes(outputMediaTypes);
                   })
                   .ConfigureApplicationPartManager(manager =>
                   {
                      var controllerFeatureProvider = manager.FeatureProviders.Single(p => p is ControllerFeatureProvider);
                      var controllerFeatureProviderIndex = manager.FeatureProviders.IndexOf(controllerFeatureProvider);

                      manager.FeatureProviders[controllerFeatureProviderIndex] = new TestControllerFeatureProvider(_controllerType);

                      manager.ApplicationParts.Add(new TestApplicationPart(_controllerType));
                   });
      }

      var app = appBuilder.Build();
      app.UseSwagger(options => options.OpenApiVersion = Constants.OpenApiSpecVersion);

      if (!ReferenceEquals(_controllerType, null))
         app.MapControllers();

      return app;
   }

   private static void RemoveUnnecessaryContentTypes(MediaTypeCollection supportedMediaTypes)
   {
      var unnecessaryContentTypes = supportedMediaTypes.Where(contentType => contentType != "application/json").ToList();

      foreach (var contentType in unnecessaryContentTypes)
      {
         supportedMediaTypes.Remove(contentType);
      }
   }

   private async Task<string> GetOpenApiJsonAsync()
   {
      App.Start();

      var testServer = (TestServer)App.Services.GetRequiredService<IServer>();
      using var client = testServer.CreateClient();
      using var response = await client.GetAsync("/swagger/test/swagger.json");

      return await response.Content.ReadAsStringAsync();
   }

   public ValueTask InitializeAsync()
   {
      return ValueTask.CompletedTask;
   }

   public async ValueTask DisposeAsync()
   {
      if (ReferenceEquals(_app, null))
         return;

      await _app.StopAsync();
      await _app.DisposeAsync();
   }
}
