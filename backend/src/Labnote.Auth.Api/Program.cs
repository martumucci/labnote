using Labnote.Application;
using Labnote.Auth.Api.Authentication;
using Labnote.Auth.Api.ExceptionHandling;
using Labnote.Auth.Api.OpenApi;
using Labnote.Infrastructure;

const string ApiTitle = "Labnote Auth API";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthenticationFeature();
builder.Services.AddAuthenticationInfrastructure(builder.Configuration);
builder.Services.AddJwtBearerAuthentication();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApiDocument(ApiTitle);

var app = builder.Build();

// Exceptions and bare error status codes (401, 404, ...) are both answered as ProblemDetails.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", $"{ApiTitle} v1"));
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
