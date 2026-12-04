using Labnote.Application.Features.Authentication;
using Labnote.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Labnote.Infrastructure.UnitTests.Authentication;

public class PasswordPolicyValidatorTests
{
    // The validator looks only at the password, so it is given no manager and an empty user.
    private static Task<IdentityResult> ValidateAsync(string? password) =>
        new PasswordPolicyValidator().ValidateAsync(manager: null!, new ApplicationUser(), password);

    [Fact]
    public async Task ValidateAsync_PasswordMeetingEveryRequirement_Succeeds()
    {
        var result = await ValidateAsync("Correct-Horse-7");

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("correct horse", new[] { "PasswordRequiresUpper", "PasswordRequiresDigit", "PasswordRequiresPunctuation" })]
    [InlineData(null, new[] { "PasswordTooShort", "PasswordRequiresUpper", "PasswordRequiresLower", "PasswordRequiresDigit", "PasswordRequiresPunctuation" })]
    public async Task ValidateAsync_PasswordMissingRequirements_FailsWithOneErrorPerMissingRequirement(
        string? password,
        string[] missingRequirements)
    {
        var result = await ValidateAsync(password);

        Assert.False(result.Succeeded);
        Assert.Equal(missingRequirements, result.Errors.Select(error => error.Code));
        Assert.All(result.Errors, error => Assert.Equal(
            PasswordPolicy.Requirements.Single(requirement => requirement.Code == error.Code).Message,
            error.Description));
    }

    [Fact]
    public void AddAuthenticationInfrastructure_IdentityPasswordValidation_UsesOnlyThePasswordPolicy()
    {
        // The container is only built, never started, so the connection string is never used.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=never-contacted.invalid;Database=none",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddAuthenticationInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var validators = scope.ServiceProvider.GetServices<IPasswordValidator<ApplicationUser>>();

        Assert.IsType<PasswordPolicyValidator>(Assert.Single(validators));
    }
}
