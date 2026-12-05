using System.Net.Mime;
using Labnote.Api.Common.Authentication;
using Labnote.Auth.Api.RateLimiting;
using Labnote.Auth.Application.Features.Authentication;
using Labnote.Auth.Application.Features.Authentication.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Labnote.Auth.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Tags("Authentication")]
// These responses describe a session, so neither the browser nor anything in between may keep a copy.
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [EndpointSummary("Registers a new user and starts their session.")]
    [HttpPost("register")]
    [Consumes(MediaTypeNames.Application.Json)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Register)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetCurrentUser), StartSession(result));
    }

    [EndpointSummary("Signs a user in and starts their session.")]
    [HttpPost("login")]
    [Consumes(MediaTypeNames.Application.Json)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, cancellationToken);

        return Ok(StartSession(result));
    }

    // Signing out must always work, so it does not require a session: one that is missing or has
    // expired ends the same way, with the cookie gone.
    [EndpointSummary("Signs the user out by deleting the session cookie.")]
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, MediaTypeNames.Application.ProblemJson)]
    public IActionResult Logout()
    {
        Response.DeleteSessionCookie();

        return NoContent();
    }

    [EndpointSummary("Returns the user the session belongs to.")]
    [HttpGet("me")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.CurrentUser)]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<UserResponse>> GetCurrentUser(CancellationToken cancellationToken)
    {
        var response = await authService.GetCurrentUserAsync(User.GetUserId(), cancellationToken);

        return Ok(response);
    }

    // The access token goes to the browser in a cookie scripts cannot read; the body never contains it.
    private AuthResponse StartSession(AuthResult result)
    {
        Response.AppendSessionCookie(result.AccessToken, result.ExpiresAt);

        return result.ToResponse();
    }
}
