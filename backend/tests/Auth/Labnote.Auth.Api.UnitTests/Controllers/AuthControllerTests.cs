using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using Labnote.Api.Common.Authentication;
using Labnote.Auth.Application.Exceptions;
using Labnote.Auth.Application.Features.Authentication;
using Labnote.Auth.Application.Features.Authentication.Dtos;
using Labnote.Auth.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Moq;

namespace Labnote.Auth.Api.UnitTests.Controllers;

// The service is set up only for the exact arguments of the current request, so a controller that
// passed anything else would get nothing back and fail the response assertions.
public class AuthControllerTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly UserResponse User = new(UserId, "ada@example.com");
    private static readonly AuthResult Session =
        new("signed.jwt.token", new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero), User);

    private readonly Mock<IAuthService> _authService = new();
    private readonly CancellationToken _requestAborted = new CancellationTokenSource().Token;

    private AuthController CreateController(string? subject)
    {
        Claim[] claims = subject is null ? [] : [new Claim("sub", subject)];
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Bearer"));

        return new AuthController(_authService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } },
        };
    }

    private AuthController CreateControllerForAnonymousCaller() =>
        new(_authService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };

    private static SetCookieHeaderValue SessionCookieSetBy(AuthController controller)
    {
        var cookie = SetCookieHeaderValue.Parse(Assert.Single(controller.Response.Headers.SetCookie));

        Assert.Equal(SessionCookies.AccessTokenName, cookie.Name.Value);

        return cookie;
    }

    // The body says who signed in and until when; the access token reaches the client in the cookie only.
    private static void AssertSessionStarted(AuthController controller, object? body)
    {
        Assert.Equal(new AuthResponse(Session.ExpiresAt, User), body);
        Assert.DoesNotContain(Session.AccessToken, JsonSerializer.Serialize(body));

        var cookie = SessionCookieSetBy(controller);
        Assert.Equal(Session.AccessToken, cookie.Value.Value);
        Assert.Equal(Session.ExpiresAt, cookie.Expires);
    }

    [Fact]
    public async Task Register_AnonymousCaller_ReturnsCreatedAndStartsSessionWithTokenOnlyInCookie()
    {
        var request = new RegisterRequest("ada@example.com", "Correct-Horse-7");
        _authService.Setup(service => service.RegisterAsync(request, _requestAborted)).ReturnsAsync(Session);
        var controller = CreateControllerForAnonymousCaller();

        var result = await controller.Register(request, _requestAborted);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Equal(nameof(AuthController.GetCurrentUser), created.ActionName);
        AssertSessionStarted(controller, created.Value);
    }

    [Fact]
    public async Task Login_AnonymousCaller_ReturnsOkAndStartsSessionWithTokenOnlyInCookie()
    {
        var request = new LoginRequest("ada@example.com", "Correct-Horse-7");
        _authService.Setup(service => service.LoginAsync(request, _requestAborted)).ReturnsAsync(Session);
        var controller = CreateControllerForAnonymousCaller();

        var result = await controller.Login(request, _requestAborted);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        AssertSessionStarted(controller, ok.Value);
    }

    [Fact]
    public async Task Login_ServiceRejectsCredentials_SetsNoSessionCookie()
    {
        var request = new LoginRequest("ada@example.com", "Wrong-Horse-7");
        _authService
            .Setup(service => service.LoginAsync(request, _requestAborted))
            .ThrowsAsync(new InvalidCredentialsException());
        var controller = CreateControllerForAnonymousCaller();

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => controller.Login(request, _requestAborted));

        Assert.Equal(0, controller.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public void Logout_CallerWithoutSession_ReturnsNoContentAndDeletesSessionCookie()
    {
        var controller = CreateControllerForAnonymousCaller();

        var result = controller.Logout();

        Assert.IsType<NoContentResult>(result);
        var cookie = SessionCookieSetBy(controller);
        Assert.Equal(string.Empty, cookie.Value.Value);
        Assert.True(cookie.Expires < DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task GetCurrentUser_AuthenticatedUser_ReturnsOkWithUserNamedByToken()
    {
        _authService.Setup(service => service.GetCurrentUserAsync(UserId, _requestAborted)).ReturnsAsync(User);

        var result = await CreateController(UserId.ToString()).GetCurrentUser(_requestAborted);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(User, ok.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task GetCurrentUser_TokenSubjectIsNotAUserId_ThrowsWithoutCallingService(string? subject)
    {
        var controller = CreateController(subject);

        await Assert.ThrowsAsync<InvalidOperationException>(() => controller.GetCurrentUser(_requestAborted));

        _authService.VerifyNoOtherCalls();
    }

    [Fact]
    public void GetCurrentUser_Endpoint_RequiresAuthorization()
    {
        var action = typeof(AuthController).GetMethod(nameof(AuthController.GetCurrentUser))!;

        Assert.NotNull(action.GetCustomAttribute<AuthorizeAttribute>());
    }

    [Fact]
    public void AuthController_EveryEndpoint_ForbidsStoringItsResponse()
    {
        var caching = typeof(AuthController).GetCustomAttribute<ResponseCacheAttribute>();

        Assert.NotNull(caching);
        Assert.True(caching.NoStore);
    }
}
