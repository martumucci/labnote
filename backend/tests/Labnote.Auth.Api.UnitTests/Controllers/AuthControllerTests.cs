using System.Reflection;
using System.Security.Claims;
using Labnote.Application.Features.Authentication;
using Labnote.Application.Features.Authentication.Dtos;
using Labnote.Auth.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Labnote.Auth.Api.UnitTests.Controllers;

// The service is set up only for the exact arguments of the current request, so a controller that
// passed anything else would get nothing back and fail the response assertions.
public class AuthControllerTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly UserResponse User = new(UserId, "ada@example.com");
    private static readonly AuthResponse Session =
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

    [Fact]
    public async Task Register_AnonymousCaller_ReturnsCreatedWithSession()
    {
        var request = new RegisterRequest("ada@example.com", "correct horse battery");
        _authService.Setup(service => service.RegisterAsync(request, _requestAborted)).ReturnsAsync(Session);

        var result = await CreateControllerForAnonymousCaller().Register(request, _requestAborted);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Equal(nameof(AuthController.GetCurrentUser), created.ActionName);
        Assert.Same(Session, created.Value);
    }

    [Fact]
    public async Task Login_AnonymousCaller_ReturnsOkWithSession()
    {
        var request = new LoginRequest("ada@example.com", "correct horse battery");
        _authService.Setup(service => service.LoginAsync(request, _requestAborted)).ReturnsAsync(Session);

        var result = await CreateControllerForAnonymousCaller().Login(request, _requestAborted);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(Session, ok.Value);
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
}
