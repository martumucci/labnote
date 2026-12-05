using Labnote.Auth.Domain;

namespace Labnote.Auth.Application.Abstractions;

/// <summary>
/// User storage and credential checks. Implemented in the infrastructure layer.
/// </summary>
public interface IIdentityManager
{
    /// <summary>
    /// Creates a user. A taken email or a rejection by the identity store is reported in the result, not thrown.
    /// </summary>
    Task<CreateUserResult> CreateUserAsync(string email, string password, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the user when the email and password match, otherwise <c>null</c>.
    /// </summary>
    Task<UserAccount?> ValidateCredentialsAsync(string email, string password, CancellationToken cancellationToken = default);

    Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
