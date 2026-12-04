using Labnote.Application.Features.Authentication;
using Microsoft.AspNetCore.Identity;

namespace Labnote.Infrastructure.Authentication;

/// <summary>
/// Makes Identity enforce the application's <see cref="PasswordPolicy"/>. It replaces Identity's built-in
/// password validator, which cannot express the policy: it accepts a space or any non-ASCII character as
/// the special character and has no maximum length.
/// </summary>
public sealed class PasswordPolicyValidator : IPasswordValidator<ApplicationUser>
{
    public Task<IdentityResult> ValidateAsync(
        UserManager<ApplicationUser> manager,
        ApplicationUser user,
        string? password)
    {
        var errors = PasswordPolicy.Requirements
            .Where(requirement => !requirement.IsMet(password ?? string.Empty))
            .Select(requirement => new IdentityError { Code = requirement.Code, Description = requirement.Message })
            .ToArray();

        return Task.FromResult(errors.Length == 0 ? IdentityResult.Success : IdentityResult.Failed(errors));
    }
}
