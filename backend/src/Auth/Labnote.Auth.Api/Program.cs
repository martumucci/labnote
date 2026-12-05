using Labnote.Api.Common.Authentication;
using Labnote.Api.Common.Csrf;
using Labnote.Api.Common.ExceptionHandling;
using Labnote.Api.Common.Mvc;
using Labnote.Api.Common.OpenApi;
using Labnote.Api.Common.RateLimiting;
using Labnote.Auth.Api.RateLimiting;
using Labnote.Auth.Application;
using Labnote.Auth.Infrastructure;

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

builder.Services.AddApiControllers();
builder.Services.AddProblemDetailsHandling();
builder.Services.AddOpenApiDocument(ApiTitle);

var app = builder.Build();

app.UseProblemDetailsHandling();

if (app.Environment.IsDevelopment())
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

app.Run();
