using Labnote.Api.Common.Authentication;
using Labnote.Api.Common.Csrf;
using Labnote.Api.Common.ExceptionHandling;
using Labnote.Api.Common.Mvc;
using Labnote.Api.Common.OpenApi;
using Labnote.Api.Common.RateLimiting;
using Labnote.Api.Common.ReverseProxy;
using Labnote.Auth.Api.RateLimiting;
using Labnote.Auth.Application;
using Labnote.Auth.Infrastructure;
using Labnote.Auth.Infrastructure.DemoData;
using Labnote.Auth.Infrastructure.Persistence;

const string ApiTitle = "Labnote Auth API";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthenticationFeature();
builder.Services.AddAuthenticationInfrastructure(builder.Configuration);
builder.Services.AddJwtBearerAuthentication(builder.Configuration);
builder.Services.AddRateLimiting(
    builder.Configuration,
    RateLimitPolicy.PerIpAddress(RateLimitPolicies.Register),
    RateLimitPolicy.PerIpAddress(RateLimitPolicies.Login),
    RateLimitPolicy.PerUser(RateLimitPolicies.CurrentUser));

builder.Services.AddReverseProxySupport(builder.Configuration);
builder.Services.AddHealthChecks();

builder.Services.AddApiControllers();
builder.Services.AddProblemDetailsHandling();
builder.Services.AddOpenApiDocument(ApiTitle);

var app = builder.Build();

app.UseReverseProxySupport();
app.UseProblemDetailsHandling();

// The API's documentation: always there during development, elsewhere only when configuration asks for it.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("OpenApi:Enabled"))
{
    app.MapOpenApiWithSwaggerUi(ApiTitle);
}

app.UseHttpsRedirection();

app.UseCsrfProtection();
app.UseAuthentication();
app.UseAuthorization();

// After authentication, so per-user policies count by the validated user id, and after authorization,
// so a request that is turned away for lacking a session does not use up anyone's allowance.
app.UseRateLimiter();

app.MapControllers();

// Answers as soon as the API serves requests: what a container health check asks.
app.MapHealthChecks("/health");

// Off by default: during development the schema is brought up to date with dotnet ef.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateAuthDatabaseAsync();
}

// The demo users have public passwords: they are for development only, so they are created only when
// configuration asks for it.
if (app.Configuration.GetValue<bool>("DemoData:Enabled"))
{
    await app.Services.SeedDemoUsersAsync();
}

app.Run();
