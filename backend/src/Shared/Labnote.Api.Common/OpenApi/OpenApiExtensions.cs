using Labnote.Api.Common.Authentication;
using Labnote.Api.Common.Csrf;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi;

namespace Labnote.Api.Common.OpenApi;

public static class OpenApiExtensions
{
    private const string SessionScheme = "SessionCookie";
    // The document is served under Swagger UI's own path and the UI refers to it relatively, so both
    // keep working when a reverse proxy serves them under a prefix of its own.
    private const string DocumentRoute = "/swagger/{documentName}/openapi.json";
    private const string DocumentUrl = "v1/openapi.json";
    private const string TooManyRequests = "429";

    private const string CsrfHeaderNote =
        $"Every POST, PUT, PATCH and DELETE request must carry the header `{CsrfProtection.HeaderName}: " +
        $"{CsrfProtection.HeaderValue}`; without it the API answers 403.";

    // Swagger UI is served by the API itself, so the browser sends it the session cookie; this adds the
    // header state-changing requests need, the same way the application's pages do.
    private const string CsrfRequestInterceptor =
        $"(request) => {{ request.headers['{CsrfProtection.HeaderName}'] = '{CsrfProtection.HeaderValue}'; return request; }}";

    /// <summary>
    /// Registers the OpenAPI document with the session cookie as its security scheme, applied to every
    /// endpoint that requires authorization.
    /// </summary>
    public static IServiceCollection AddOpenApiDocument(this IServiceCollection services, string title) =>
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo { Title = title, Version = "v1", Description = CsrfHeaderNote };

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[SessionScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Cookie,
                    Name = SessionCookies.AccessTokenName,
                    Description = "Session cookie set by the Auth API's register and login endpoints.",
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
                        [new OpenApiSecuritySchemeReference(SessionScheme, context.Document)] = [],
                    });
                }

                // A rate limited endpoint says when to come back.
                if (operation.Responses is { } responses
                    && responses.TryGetValue(TooManyRequests, out var response)
                    && response is OpenApiResponse tooManyRequests)
                {
                    tooManyRequests.Headers ??= new Dictionary<string, IOpenApiHeader>();
                    tooManyRequests.Headers[HeaderNames.RetryAfter] = new OpenApiHeader
                    {
                        Description = "Seconds after which the request is certain to be accepted again.",
                        Schema = new OpenApiSchema { Type = JsonSchemaType.Integer },
                    };
                }

                return Task.CompletedTask;
            });
        });

    /// <summary>
    /// Serves the OpenAPI document and Swagger UI (at <c>/swagger</c>). Its requests use the session of
    /// whoever signed in through the Auth API in the same browser.
    /// </summary>
    public static WebApplication MapOpenApiWithSwaggerUi(this WebApplication app, string title)
    {
        app.MapOpenApi(DocumentRoute);
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint(DocumentUrl, $"{title} v1");
            options.UseRequestInterceptor(CsrfRequestInterceptor);
        });

        return app;
    }
}
