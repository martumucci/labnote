using Labnote.Api.Common.Authentication;
using Labnote.Api.Common.Csrf;
using Labnote.Api.Common.ExceptionHandling;
using Labnote.Api.Common.Mvc;
using Labnote.Api.Common.OpenApi;
using Labnote.Tasks.Application;
using Labnote.Tasks.Infrastructure;

const string ApiTitle = "Labnote Tasks API";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddResearchTaskFeature();
builder.Services.AddResearchTaskInfrastructure(builder.Configuration);
builder.Services.AddJwtBearerAuthentication(builder.Configuration);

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

app.MapControllers();

app.Run();
