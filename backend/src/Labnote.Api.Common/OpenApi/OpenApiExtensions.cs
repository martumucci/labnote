using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace Labnote.Api.Common.OpenApi;

public static class OpenApiExtensions
{
    private const string BearerScheme = JwtBearerDefaults.AuthenticationScheme;
    private const string DocumentPath = "/openapi/v1.json";

    /// <summary>
    /// Registers the OpenAPI document with a JWT bearer security scheme, applied to every endpoint
    /// that requires authorization.
    /// </summary>
    public static IServiceCollection AddOpenApiDocument(this IServiceCollection services, string title) =>
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo { Title = title, Version = "v1" };

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Access token returned by the Auth API's register and login endpoints.",
                };

                return Task.CompletedTask;
            });

            // A nullable field may be left out of a request, so it is not listed as required.
            options.AddSchemaTransformer((schema, _, _) =>
            {
                if (schema.Required is { Count: > 0 } required && schema.Properties is { } properties)
                {
                    foreach (var (name, property) in properties)
                    {
                        if (property.Type is { } type && type.HasFlag(JsonSchemaType.Null))
                        {
                            required.Remove(name);
                        }
                    }
                }

                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;

                if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
                {
                    operation.Security ??= [];
                    operation.Security.Add(new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = [],
                    });
                }

                return Task.CompletedTask;
            });
        });

    /// <summary>
    /// Serves the OpenAPI document and Swagger UI (at <c>/swagger</c>, with an Authorize button for the token).
    /// </summary>
    public static WebApplication MapOpenApiWithSwaggerUi(this WebApplication app, string title)
    {
        app.MapOpenApi();
        app.UseSwaggerUI(options => options.SwaggerEndpoint(DocumentPath, $"{title} v1"));

        return app;
    }
}
