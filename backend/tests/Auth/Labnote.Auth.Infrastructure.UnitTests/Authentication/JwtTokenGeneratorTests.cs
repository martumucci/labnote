using System.Text;
using Labnote.Auth.Domain;
using Labnote.Auth.Infrastructure.Authentication;
using Labnote.Jwt;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Labnote.Auth.Infrastructure.UnitTests.Authentication;

public class JwtTokenGeneratorTests
{
    private const string Issuer = "labnote-auth";
    private const string Audience = "labnote-api";
    private const string SigningKey = "unit-test-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz";

    private static readonly UserAccount User = new(Guid.NewGuid(), "ada@example.com");
    private static readonly JsonWebTokenHandler Handler = new();

    private static JwtTokenGenerator CreateGenerator(int expirationMinutes = 60) =>
        new(Options.Create(new JwtOptions
        {
            Issuer = Issuer,
            Audience = Audience,
            SigningKey = SigningKey,
            ExpirationMinutes = expirationMinutes,
        }));

    private static Task<TokenValidationResult> VerifySignatureAsync(string token, string signingKey) =>
        Handler.ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
        });

    [Fact]
    public void Generate_AnyUser_IssuesTokenIdentifyingUserForConfiguredIssuerAndAudience()
    {
        var token = CreateGenerator().Generate(User);

        var jwt = Handler.ReadJsonWebToken(token.Value);
        Assert.Equal(User.Id.ToString(), jwt.Subject);
        Assert.Equal(User.Email, jwt.GetClaim(JwtRegisteredClaimNames.Email).Value);
        Assert.Equal(Issuer, jwt.Issuer);
        Assert.Equal([Audience], jwt.Audiences);
    }

    [Fact]
    public async Task Generate_AnyUser_SignsTokenWithHmacSha256UsingConfiguredKey()
    {
        var token = CreateGenerator().Generate(User);

        var signedWithConfiguredKey = await VerifySignatureAsync(token.Value, SigningKey);
        var signedWithAnotherKey = await VerifySignatureAsync(token.Value, SigningKey.ToUpperInvariant());
        Assert.Equal(SecurityAlgorithms.HmacSha256, Handler.ReadJsonWebToken(token.Value).Alg);
        Assert.True(signedWithConfiguredKey.IsValid);
        Assert.False(signedWithAnotherKey.IsValid);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(60)]
    public void Generate_ConfiguredLifetime_ExpiresThatManyMinutesAfterIssue(int expirationMinutes)
    {
        // Token timestamps have one-second precision, so the earliest possible issue time is truncated too.
        var earliestIssue = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

        var token = CreateGenerator(expirationMinutes).Generate(User);

        var latestIssue = DateTimeOffset.UtcNow;
        var jwt = Handler.ReadJsonWebToken(token.Value);
        Assert.InRange(
            token.ExpiresAt,
            earliestIssue.AddMinutes(expirationMinutes),
            latestIssue.AddMinutes(expirationMinutes));
        Assert.Equal(token.ExpiresAt.UtcDateTime, jwt.ValidTo);
        Assert.Equal(TimeSpan.FromMinutes(expirationMinutes), jwt.ValidTo - jwt.IssuedAt);
        Assert.Equal(jwt.IssuedAt, jwt.ValidFrom);
    }

    [Fact]
    public void Generate_CalledTwiceForSameUser_IssuesTokensWithDistinctIds()
    {
        var generator = CreateGenerator();

        var first = Handler.ReadJsonWebToken(generator.Generate(User).Value);
        var second = Handler.ReadJsonWebToken(generator.Generate(User).Value);

        Assert.False(string.IsNullOrEmpty(first.Id));
        Assert.NotEqual(first.Id, second.Id);
    }
}
