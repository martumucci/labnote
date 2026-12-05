using Labnote.Api.Common.Csrf;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using Moq;

namespace Labnote.Api.Common.UnitTests.Csrf;

// The middleware is internal, so it is placed in front of an endpoint the way the APIs do it: with
// UseCsrfProtection. The pipeline is built and invoked in memory; nothing is hosted.
public sealed class CsrfProtectionTests : IDisposable
{
    private readonly Mock<IProblemDetailsService> _problemDetailsService = new();
    private readonly ServiceProvider _provider;
    private readonly RequestDelegate _pipeline;
    private readonly DefaultHttpContext _httpContext = new();

    private ProblemDetails? _response;
    private bool _endpointReached;

    public CsrfProtectionTests()
    {
        _problemDetailsService
            .Setup(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback((ProblemDetailsContext context) => _response = context.ProblemDetails)
            .ReturnsAsync(true);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_problemDetailsService.Object);
        _provider = services.BuildServiceProvider();

        var app = new ApplicationBuilder(_provider);
        app.UseCsrfProtection();
        app.Run(_ =>
        {
            _endpointReached = true;
            return Task.CompletedTask;
        });
        _pipeline = app.Build();
    }

    public void Dispose() => _provider.Dispose();

    private Task SendAsync(string method, StringValues? requestHeader = null)
    {
        _httpContext.Request.Method = method;

        if (requestHeader is not null)
        {
            _httpContext.Request.Headers[CsrfProtection.HeaderName] = requestHeader.Value;
        }

        return _pipeline(_httpContext);
    }

    private void AssertRejected()
    {
        Assert.False(_endpointReached);
        Assert.Equal(StatusCodes.Status403Forbidden, _httpContext.Response.StatusCode);
        Assert.NotNull(_response);
        Assert.Equal(StatusCodes.Status403Forbidden, _response.Status);
        Assert.Contains(CsrfProtection.HeaderName, _response.Detail);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task UseCsrfProtection_StateChangingRequestWithoutHeader_IsAnsweredWith403BeforeTheEndpoint(string method)
    {
        await SendAsync(method);

        AssertRejected();
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("true")]
    public async Task UseCsrfProtection_StateChangingRequestWithAnotherHeaderValue_IsRejected(string headerValue)
    {
        await SendAsync("POST", headerValue);

        AssertRejected();
    }

    [Fact]
    public async Task UseCsrfProtection_StateChangingRequestWithHeaderSentTwice_IsRejected()
    {
        await SendAsync("POST", new StringValues([CsrfProtection.HeaderValue, CsrfProtection.HeaderValue]));

        AssertRejected();
    }

    [Fact]
    public async Task UseCsrfProtection_StateChangingRequestWithHeader_ReachesTheEndpoint()
    {
        await SendAsync("POST", CsrfProtection.HeaderValue);

        Assert.True(_endpointReached);
        Assert.Null(_response);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    [InlineData("TRACE")]
    public async Task UseCsrfProtection_ReadOnlyRequestWithoutHeader_ReachesTheEndpoint(string method)
    {
        await SendAsync(method);

        Assert.True(_endpointReached);
        Assert.Null(_response);
    }
}
