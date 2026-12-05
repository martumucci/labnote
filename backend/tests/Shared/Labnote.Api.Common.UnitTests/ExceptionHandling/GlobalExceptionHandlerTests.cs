using System.Text.Json;
using Labnote.Api.Common.ExceptionHandling;
using Labnote.SharedKernel.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Labnote.Api.Common.UnitTests.ExceptionHandling;

// The handler is internal, so it is obtained the way the APIs get it: through AddProblemDetailsHandling.
// The response writer and the logger are mocked to capture what the handler sends to each.
public sealed class GlobalExceptionHandlerTests : IDisposable
{
    private readonly Mock<IProblemDetailsService> _problemDetailsService = new();
    private readonly Mock<ILogger> _logger = new();
    private readonly ServiceProvider _provider;
    private readonly IExceptionHandler _handler;
    private readonly DefaultHttpContext _httpContext = new();

    private ProblemDetails? _response;

    public GlobalExceptionHandlerTests()
    {
        _problemDetailsService
            .Setup(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback((ProblemDetailsContext context) => _response = context.ProblemDetails)
            .ReturnsAsync(true);

        var loggerProvider = new Mock<ILoggerProvider>();
        loggerProvider.Setup(provider => provider.CreateLogger(It.IsAny<string>())).Returns(_logger.Object);

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(loggerProvider.Object));
        services.AddSingleton(_problemDetailsService.Object);
        services.AddProblemDetailsHandling();

        _provider = services.BuildServiceProvider();
        _handler = _provider.GetRequiredService<IExceptionHandler>();
    }

    public void Dispose() => _provider.Dispose();

    private async Task<ProblemDetails> HandleAsync(Exception exception)
    {
        var handled = await _handler.TryHandleAsync(_httpContext, exception, CancellationToken.None);

        Assert.True(handled);
        Assert.NotNull(_response);

        return _response;
    }

    public static TheoryData<Exception, int> ExpectedExceptions => new()
    {
        { new DomainException("Title is required."), StatusCodes.Status400BadRequest },
        { new UnauthorizedException("Invalid email or password."), StatusCodes.Status401Unauthorized },
        { new NotFoundException("Research task was not found."), StatusCodes.Status404NotFound },
        { new ConflictException("A user with this email address already exists."), StatusCodes.Status409Conflict },
    };

    [Theory]
    [MemberData(nameof(ExpectedExceptions))]
    public async Task TryHandleAsync_ApplicationOrDomainException_RespondsWithItsStatusCodeAndMessage(
        Exception exception,
        int expectedStatusCode)
    {
        var problem = await HandleAsync(exception);

        Assert.Equal(expectedStatusCode, _httpContext.Response.StatusCode);
        Assert.Equal(expectedStatusCode, problem.Status);
        Assert.Equal(exception.Message, problem.Detail);
    }

    [Fact]
    public async Task TryHandleAsync_RequestValidationException_RespondsWith400AndErrorsPerField()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["Title"] = ["'Title' must not be empty."],
            ["Category"] = ["'Category' has a range of values which does not include '0'."],
        };

        var problem = await HandleAsync(new RequestValidationException(errors));

        var validationProblem = Assert.IsType<HttpValidationProblemDetails>(problem);
        Assert.Equal(StatusCodes.Status400BadRequest, _httpContext.Response.StatusCode);
        Assert.Equal(StatusCodes.Status400BadRequest, validationProblem.Status);
        Assert.Equal(errors, validationProblem.Errors);
    }

    [Fact]
    public async Task TryHandleAsync_UnexpectedException_RespondsWith500WithoutExposingTheException()
    {
        var exception = new InvalidOperationException(
            "Login failed for Host=db.internal;Password=hunter2",
            new TimeoutException("Inner failure at 10.0.0.12"));

        var problem = await HandleAsync(exception);

        var body = JsonSerializer.Serialize(problem);
        Assert.Equal(StatusCodes.Status500InternalServerError, _httpContext.Response.StatusCode);
        Assert.Equal(StatusCodes.Status500InternalServerError, problem.Status);
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
        Assert.Empty(problem.Extensions);
        Assert.DoesNotContain("hunter2", body);
        Assert.DoesNotContain("db.internal", body);
        Assert.DoesNotContain("10.0.0.12", body);
        Assert.DoesNotContain("Exception", body);
    }

    [Fact]
    public async Task TryHandleAsync_UnexpectedException_LogsItAsError()
    {
        var exception = new InvalidOperationException("Something broke.");

        await HandleAsync(exception);

        _logger.Verify(
            logger => logger.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
