using System.Security.Claims;
using System.Text;
using Labnote.Api.Common.Authentication;
using Labnote.Auth.Domain;
using Labnote.Auth.Infrastructure.Authentication;
using Labnote.Jwt;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Labnote.Api.Common.UnitTests.Authentication;

// The bearer options are read from a container that is only built, never hosted. Tokens are then checked
// with the token handler and validation parameters those options carry, which is what the bearer
// middleware does for each request. Where the token is read from is checked by running the bearer
// handler itself on a request built in memory.
public sealed class JwtBearerAuthenticationExtensionsTests : IDisposable
{
    private const string Issuer = "labnote-auth";
    private const string Audience = "labnote-api";

    // 64 characters, so the same key can also sign with HMAC-SHA512 for the wrong-algorithm case.
    private const string SigningKey = "unit-test-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz-0123";
    private const string AnotherSigningKey = "another-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz-012345";

    private readonly ServiceProvider _provider;
    private readonly JwtBearerOptions _bearerOptions;

    public JwtBearerAuthenticationExtensionsTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = Issuer,
                ["Jwt:Audience"] = Audience,
                ["Jwt:SigningKey"] = SigningKey,
                ["Jwt:ExpirationMinutes"] = "60",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddJwtBearerAuthentication(configuration);

        _provider = services.BuildServiceProvider();
        _bearerOptions = _provider
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
    }

    public void Dispose() => _provider.Dispose();

    public enum TokenFlaw
    {
        WrongIssuer,
        WrongAudience,
        WrongSigningKey,
        WrongAlgorithm,
        Unsigned,
        ExpiredTwoMinutesAgo,
    }

    private static SigningCredentials Sign(string key, string algorithm) =>
        new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), algorithm);

    /// <summary>
    /// Creates a token the APIs accept, then lets <paramref name="alter"/> change one thing about it.
    /// </summary>
    private static string CreateToken(Action<SecurityTokenDescriptor>? alter = null)
    {
        var now = DateTime.UtcNow;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            IssuedAt = now.AddMinutes(-10),
            NotBefore = now.AddMinutes(-10),
            Expires = now.AddMinutes(10),
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = Guid.NewGuid().ToString() },
            SigningCredentials = Sign(SigningKey, SecurityAlgorithms.HmacSha256),
        };

        alter?.Invoke(descriptor);

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    private static string CreateToken(TokenFlaw flaw) =>
        CreateToken(descriptor =>
        {
            switch (flaw)
            {
                case TokenFlaw.WrongIssuer:
                    descriptor.Issuer = "another-issuer";
                    break;
                case TokenFlaw.WrongAudience:
                    descriptor.Audience = "another-audience";
                    break;
                case TokenFlaw.WrongSigningKey:
                    descriptor.SigningCredentials = Sign(AnotherSigningKey, SecurityAlgorithms.HmacSha256);
                    break;
                case TokenFlaw.WrongAlgorithm:
                    descriptor.SigningCredentials = Sign(SigningKey, SecurityAlgorithms.HmacSha512);
                    break;
                case TokenFlaw.Unsigned:
                    descriptor.SigningCredentials = null;
                    break;
                case TokenFlaw.ExpiredTwoMinutesAgo:
                    descriptor.Expires = DateTime.UtcNow.AddMinutes(-2);
                    break;
            }
        });

    private Task<TokenValidationResult> ValidateAsync(string token) =>
        Assert.Single(_bearerOptions.TokenHandlers)
            .ValidateTokenAsync(token, _bearerOptions.TokenValidationParameters);

    /// <summary>
    /// Authenticates a request the way the authentication middleware does, with the bearer handler.
    /// </summary>
    private async Task<AuthenticateResult> AuthenticateAsync(string? sessionCookie, string? authorizationHeader = null)
    {
        using var scope = _provider.CreateScope();
        var httpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        if (sessionCookie is not null)
        {
            httpContext.Request.Headers.Cookie = $"{SessionCookies.AccessTokenName}={sessionCookie}";
        }

        if (authorizationHeader is not null)
        {
            httpContext.Request.Headers.Authorization = authorizationHeader;
        }

        return await httpContext.AuthenticateAsync();
    }

    private TokenValidatedContext TokenValidatedContextFor(ClaimsPrincipal principal) =>
        new(
            new DefaultHttpContext(),
            new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, displayName: null, typeof(JwtBearerHandler)),
            _bearerOptions)
        {
            Principal = principal,
        };

    [Fact]
    public async Task TokenValidation_TokenIssuedByTokenGeneratorWithSameSettings_IsAcceptedAndIdentifiesUser()
    {
        var user = new UserAccount(Guid.NewGuid(), "ada@example.com");
        var generator = new JwtTokenGenerator(_provider.GetRequiredService<IOptions<JwtOptions>>());

        var result = await ValidateAsync(generator.Generate(user).Value);

        Assert.True(result.IsValid);
        Assert.True(new ClaimsPrincipal(result.ClaimsIdentity).TryGetUserId(out var userId));
        Assert.Equal(user.Id, userId);
    }

    [Theory]
    [InlineData(TokenFlaw.WrongIssuer, typeof(SecurityTokenInvalidIssuerException))]
    [InlineData(TokenFlaw.WrongAudience, typeof(SecurityTokenInvalidAudienceException))]
    [InlineData(TokenFlaw.WrongSigningKey, typeof(SecurityTokenInvalidSignatureException))]
    [InlineData(TokenFlaw.WrongAlgorithm, typeof(SecurityTokenInvalidSignatureException))]
    [InlineData(TokenFlaw.Unsigned, typeof(SecurityTokenInvalidSignatureException))]
    [InlineData(TokenFlaw.ExpiredTwoMinutesAgo, typeof(SecurityTokenExpiredException))]
    public async Task TokenValidation_TokenWithOneFlaw_IsRejectedForThatFlaw(TokenFlaw flaw, Type expectedFailure)
    {
        var token = CreateToken(flaw);

        var result = await ValidateAsync(token);

        Assert.False(result.IsValid);
        Assert.IsAssignableFrom(expectedFailure, result.Exception);
    }

    [Fact]
    public async Task TokenValidation_TokenExpiredWithinClockSkew_IsStillAccepted()
    {
        var token = CreateToken(descriptor => descriptor.Expires = DateTime.UtcNow.AddSeconds(-5));

        var result = await ValidateAsync(token);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Authentication_ValidTokenInSessionCookie_AuthenticatesItsUser()
    {
        var userId = Guid.NewGuid();
        var token = CreateToken(descriptor => descriptor.Claims[JwtRegisteredClaimNames.Sub] = userId.ToString());

        var result = await AuthenticateAsync(sessionCookie: token);

        Assert.True(result.Succeeded);
        Assert.Equal(userId, result.Principal.GetUserId());
    }

    // The token is accepted from the session cookie only. Without the cookie, or with an empty one, a
    // perfectly valid token in the Authorization header authenticates nobody.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Authentication_ValidTokenOnlyInAuthorizationHeader_LeavesRequestAnonymous(string? sessionCookie)
    {
        var result = await AuthenticateAsync(sessionCookie, authorizationHeader: $"Bearer {CreateToken()}");

        Assert.True(result.None);
        Assert.False(result.Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task OnTokenValidated_ValidlySignedTokenWhoseSubjectIsNotAUserId_FailsAuthentication(string? subject)
    {
        var token = CreateToken(descriptor =>
        {
            descriptor.Claims.Remove(JwtRegisteredClaimNames.Sub);

            if (subject is not null)
            {
                descriptor.Claims[JwtRegisteredClaimNames.Sub] = subject;
            }
        });
        var validation = await ValidateAsync(token);
        var context = TokenValidatedContextFor(new ClaimsPrincipal(validation.ClaimsIdentity));

        await _bearerOptions.Events.OnTokenValidated(context);

        // The signature, issuer, audience and lifetime are all fine; only the subject is unusable.
        Assert.True(validation.IsValid);
        Assert.NotNull(context.Result?.Failure);
    }

    [Fact]
    public async Task OnTokenValidated_ValidlySignedTokenWhoseSubjectIsAUserId_KeepsTokenAccepted()
    {
        var validation = await ValidateAsync(CreateToken());
        var context = TokenValidatedContextFor(new ClaimsPrincipal(validation.ClaimsIdentity));

        await _bearerOptions.Events.OnTokenValidated(context);

        Assert.True(validation.IsValid);
        Assert.Null(context.Result);
    }
}
