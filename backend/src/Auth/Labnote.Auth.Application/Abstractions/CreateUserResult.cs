using System.Diagnostics.CodeAnalysis;
using Labnote.Auth.Domain;

namespace Labnote.Auth.Application.Abstractions;

/// <summary>
/// Outcome of <see cref="IIdentityManager.CreateUserAsync"/>: the created user, a duplicate email,
/// or a rejection by the identity store (for example its password policy).
/// </summary>
public sealed class CreateUserResult
{
    private static readonly IReadOnlyDictionary<string, string[]> NoErrors = new Dictionary<string, string[]>();

    private CreateUserResult(UserAccount? user, bool isDuplicateEmail, IReadOnlyDictionary<string, string[]> errors)
    {
        User = user;
        IsDuplicateEmail = isDuplicateEmail;
        Errors = errors;
    }

    public UserAccount? User { get; }

    [MemberNotNullWhen(true, nameof(User))]
    public bool Succeeded => User is not null;

    public bool IsDuplicateEmail { get; }

    /// <summary>
    /// Rejection messages keyed by request field name, such as "Password". Empty unless the user was rejected.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public static CreateUserResult Success(UserAccount user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new CreateUserResult(user, isDuplicateEmail: false, NoErrors);
    }

    public static CreateUserResult DuplicateEmail() =>
        new(user: null, isDuplicateEmail: true, NoErrors);

    public static CreateUserResult Rejected(IReadOnlyDictionary<string, string[]> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return new CreateUserResult(user: null, isDuplicateEmail: false, errors);
    }
}
