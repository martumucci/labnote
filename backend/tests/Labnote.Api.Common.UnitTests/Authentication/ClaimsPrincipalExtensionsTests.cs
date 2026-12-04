using System.Security.Claims;
using Labnote.Api.Common.Authentication;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Labnote.Api.Common.UnitTests.Authentication;

public class ClaimsPrincipalExtensionsTests
{
    private static ClaimsPrincipal PrincipalWithSubject(string? subject)
    {
        Claim[] claims = subject is null ? [] : [new Claim(JwtRegisteredClaimNames.Sub, subject)];

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Bearer"));
    }

    [Fact]
    public void TryGetUserId_SubjectIsGuid_ReturnsTrueWithUserId()
    {
        var expected = Guid.NewGuid();

        var found = PrincipalWithSubject(expected.ToString()).TryGetUserId(out var userId);

        Assert.True(found);
        Assert.Equal(expected, userId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("42")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("00000000000000000000000000000000")]
    public void TryGetUserId_SubjectMissingMalformedOrEmptyGuid_ReturnsFalse(string? subject)
    {
        var found = PrincipalWithSubject(subject).TryGetUserId(out var userId);

        Assert.False(found);
        Assert.Equal(Guid.Empty, userId);
    }

    [Fact]
    public void GetUserId_SubjectIsGuid_ReturnsUserId()
    {
        var expected = Guid.NewGuid();

        var userId = PrincipalWithSubject(expected.ToString()).GetUserId();

        Assert.Equal(expected, userId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void GetUserId_SubjectMissingMalformedOrEmptyGuid_ThrowsInvalidOperationException(string? subject)
    {
        var principal = PrincipalWithSubject(subject);

        Assert.Throws<InvalidOperationException>(() => principal.GetUserId());
    }
}
