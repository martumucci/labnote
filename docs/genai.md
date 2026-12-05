# Generative AI Exercise

## Tool and Objective

**Tool:** Claude Code

The objective was to implement a RESTful API for managing research tasks, supporting CRUD operations and associating each task with an authenticated user.

At the time of the prompt, the Domain, Application and Infrastructure layers were already implemented, along with the Auth API and PostgreSQL persistence.

The goal was to integrate the existing components rather than generate an isolated CRUD application from scratch.

## Original Prompt

The following prompt was used to generate the initial Tasks API implementation:

> Cool. So, the domain, infrastructure and application layers are already implemented and so is the Auth.Api which is pointing to postgresql in a docker container. Lets now implement the Tasks resful api. it needs to be able to create, list, retrieve, update and delete research tasks. each task has a title, an optional description, status, category, duedate and user. Reuse the existing application services, dtos, validators and repositories. All endpoints in controllers must require a valid jwt issued by auth api, so configure jwt bearer validation using the same algo and key stored in user secrets for development, and enforce expiration. make sure that users can only access and modify their own tasks.
>
> Use http verbs and status codes, handle invalid requests, missing resources, unauthorized requests, and unexpected errors with problem details. return 404 for bot nonexisting tasks and unownd exiting tasks so we don't expose unnecesary info.
>
> configure DI, openapi, and swaggerui with jwt support reusing common config from auth api where it can be reused without coupling the two apis, do not expose or hardcode any secrets.
>
> Use async methods and cancellation tokens.

The prompt provided architectural context, functional requirements, security constraints and implementation guidelines instead of relying on the tool to make those decisions independently.

## Generated Output

Claude Code generated:

- The research tasks controller with all five CRUD endpoints.
- Dependency injection and middleware configuration.
- JWT authentication and authorization.
- Shared exception handling and ProblemDetails responses.
- OpenAPI and Swagger configuration.
- HTTP request examples for testing the API.

It also introduced `Labnote.Api.Common` to centralize reusable HTTP components without introducing direct dependencies between the two APIs.

### Representative Generated Code

The following excerpts show the initial dependency injection and middleware configuration generated for the Tasks API:

```csharp
builder.Services.AddResearchTaskFeature();
builder.Services.AddResearchTaskInfrastructure(builder.Configuration);
builder.Services.AddJwtBearerAuthentication(builder.Configuration);
```

```csharp
builder.Services.AddProblemDetailsHandling();
builder.Services.AddOpenApiDocument(ApiTitle);

var app = builder.Build();

app.UseProblemDetailsHandling();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApiWithSwaggerUi(ApiTitle);
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
```

The generated endpoints followed these HTTP conventions:

| Operation | Method | Endpoint | Success |
| --- | --- | --- | --- |
| List tasks | GET | `/api/tasks` | 200 |
| Retrieve task | GET | `/api/tasks/{id}` | 200 |
| Create task | POST | `/api/tasks` | 201 |
| Update task | PUT | `/api/tasks/{id}` | 200 |
| Delete task | DELETE | `/api/tasks/{id}` | 204 |

The initial implementation obtained the user's identity from the JWT rather than accepting a user identifier from the request body.

These excerpts represent the initial implementation. The final API includes additional security and architectural improvements introduced during subsequent iterations.

## Reviewing and Improving the Output

The generated implementation was reviewed before being accepted. In particular, I identified three cases where the code was technically functional but did not enforce the intended application constraints.

### 1. Rejecting Numeric Enum Values

The initial implementation configured JSON enum serialization using:

```csharp
new JsonStringEnumConverter()
```

Although this serializes enum values as strings, it also accepts numeric values during deserialization by default.

This was inconsistent with the intended API contract, where task statuses and categories are represented by their names.

I explicitly disabled integer values:

```csharp
new JsonStringEnumConverter(allowIntegerValues: false)
```

This ensures that clients use values such as `Pending` and `LiteratureReview` instead of numeric representations.

### 2. Rejecting Empty User Identifiers

The generated JWT validation checked whether the subject claim could be parsed as a GUID.

However, `Guid.TryParse` also accepts `Guid.Empty`, which is syntactically valid but does not represent a valid user identifier in the application.

I identified this edge case and provided the following follow-up instruction:

> looks good, however tryparse accepts an empty guid which we do not want please correct that

The validation was updated to require both successful parsing and a non-empty identifier:

```csharp
Guid.TryParse(subject, out var userId) &&
userId != Guid.Empty
```

This illustrates the importance of distinguishing syntactic validation from domain-level validity when reviewing generated code.

### 3. Protecting Internal Implementation Details

During the initial verification, JSON parsing errors were found to expose internal .NET type names.

The generated implementation was subsequently adjusted to return generic validation messages instead of exposing parser details.

Unexpected exceptions are logged internally, while clients receive a standardized ProblemDetails response containing a trace identifier.

## Authentication and Security Improvements

The initial API used JWT bearer authentication through the Authorization header.

During subsequent development, I decided to move token transport to an HttpOnly cookie to avoid exposing access tokens to frontend JavaScript and to support browser sessions shared across tabs.

This required additional security decisions:

- Secure, HttpOnly and SameSite=Strict cookie attributes.
- The `__Host-` cookie prefix.
- Explicit CSRF protection for state-changing requests.
- Independent JWT validation by each API.
- Resource-level authorization based on task ownership.
- Configurable rate limiting using ASP.NET Core's native middleware.
- Forwarded headers accepted only from explicitly trusted reverse proxies.

The architecture was also refined so that Auth and Tasks have separate Domain, Application and Infrastructure projects, sharing only reusable cross-cutting components.

## Validation

The generated implementation was validated through code inspection, compilation, automated tests and functional API requests.

### Functional and Security Checks

| Scenario | Expected Result |
| --- | --- |
| Create a valid task | 201 Created |
| Retrieve owned tasks | 200 OK |
| Update an owned task | 200 OK |
| Delete an owned task | 204 No Content |
| Access a protected endpoint without authentication | 401 Unauthorized |
| Submit an expired or manipulated JWT | 401 Unauthorized |
| Submit a JWT with an invalid issuer, audience or signing key | 401 Unauthorized |
| Submit a JWT with an empty user identifier | 401 Unauthorized |
| Access a nonexistent task | 404 Not Found |
| Access another user's task | 404 Not Found |
| Delete another user's task | 404 Not Found |
| Submit an empty task title | 400 Bad Request |
| Submit a numeric enum value | 400 Bad Request |
| Submit a state-changing request without the CSRF header | 403 Forbidden |
| Exceed a configured rate limit | 429 Too Many Requests |

Returning the same response for nonexistent and unauthorized resources was an intentional decision to prevent resource existence disclosure.

### Automated Testing

The backend unit test suite uses xUnit and Moq and covers:

- Domain entities and invariants.
- Application services and validators.
- Repository behavior.
- Authentication components.
- API controllers.
- Shared HTTP components.

At the final Docker verification stage, all 198 backend unit tests passed.

The complete application was also verified against PostgreSQL, including authentication, CRUD operations, user data isolation, rate limiting and persistence across container restarts.

Run the backend unit tests with:

```bash
dotnet test backend/Labnote.slnx
```

## Final Assessment

Claude Code was used as an implementation assistant within an architecture and set of requirements that I defined.

The generated code was not accepted solely because it compiled or produced successful responses. Its architectural dependencies, security assumptions, validation behavior and HTTP contracts were reviewed and refined throughout development.

The final implementation reflects an iterative process of architectural design, AI-assisted implementation, developer review, targeted corrections and testing.
