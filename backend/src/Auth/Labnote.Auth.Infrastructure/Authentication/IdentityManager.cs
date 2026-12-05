using Labnote.Auth.Application.Abstractions;
using Labnote.Auth.Application.Features.Authentication.Dtos;
using Labnote.Auth.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Labnote.Auth.Infrastructure.Authentication;

public sealed class IdentityManager(UserManager<ApplicationUser> userManager) : IIdentityManager
{
    public async Task<CreateUserResult> CreateUserAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        // UserManager's write methods take no cancellation token, so honour one that is already cancelled.
        cancellationToken.ThrowIfCancellationRequested();

        // The email doubles as the user name: Identity requires one and the application has no separate name.
        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = email, Email = email };

        IdentityResult result;
        try
        {
            result = await userManager.CreateAsync(user, password);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            // Two registrations for the same email both passed Identity's check; the unique index rejected the second.
            return CreateUserResult.DuplicateEmail();
        }

        if (result.Succeeded)
        {
            return CreateUserResult.Success(ToAccount(user));
        }

        return result.Errors.Any(IsDuplicate)
            ? CreateUserResult.DuplicateEmail()
            : CreateUserResult.Rejected(ToFieldErrors(result.Errors));
    }

    public async Task<UserAccount?> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        // Queried through Users rather than FindByEmailAsync so the lookup can be cancelled.
        var normalizedEmail = userManager.NormalizeEmail(email);
        var user = await userManager.Users
            .FirstOrDefaultAsync(candidate => candidate.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null || !await userManager.CheckPasswordAsync(user, password))
        {
            return null;
        }

        return ToAccount(user);
    }

    public Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        userManager.Users
            .Where(user => user.Id == userId)
            .Select(user => new UserAccount(user.Id, user.Email!))
            .FirstOrDefaultAsync(cancellationToken);

    private static UserAccount ToAccount(ApplicationUser user) => new(user.Id, user.Email!);

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static bool IsDuplicate(IdentityError error) =>
        error.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName);

    // Identity reports errors by code; group them under the request field each one is about.
    private static Dictionary<string, string[]> ToFieldErrors(IEnumerable<IdentityError> errors) =>
        errors
            .GroupBy(error => error.Code.StartsWith("Password", StringComparison.Ordinal)
                ? nameof(RegisterRequest.Password)
                : nameof(RegisterRequest.Email))
            .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray());
}
