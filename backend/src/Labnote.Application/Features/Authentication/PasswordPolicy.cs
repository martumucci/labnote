namespace Labnote.Application.Features.Authentication;

/// <summary>
/// The rules a new password must meet. The registration validator and the identity store both enforce
/// this one list, so they cannot disagree. A password is checked exactly as typed: it is never trimmed.
/// </summary>
public static class PasswordPolicy
{
    /// <summary>
    /// Every requirement, in the order their messages are reported. Each is checked on its own, so a
    /// password is told about all the requirements it misses, not only the first.
    /// </summary>
    public static IReadOnlyList<PasswordRequirement> Requirements { get; } =
    [
        new(
            "PasswordTooShort",
            $"Password must be at least {AuthConstraints.PasswordMinLength} characters long.",
            password => password.Length >= AuthConstraints.PasswordMinLength),
        new(
            "PasswordTooLong",
            $"Password must be at most {AuthConstraints.PasswordMaxLength} characters long.",
            password => password.Length <= AuthConstraints.PasswordMaxLength),
        new(
            "PasswordRequiresUpper",
            "Password must contain at least one uppercase letter (A-Z).",
            password => password.Any(char.IsAsciiLetterUpper)),
        new(
            "PasswordRequiresLower",
            "Password must contain at least one lowercase letter (a-z).",
            password => password.Any(char.IsAsciiLetterLower)),
        new(
            "PasswordRequiresDigit",
            "Password must contain at least one digit (0-9).",
            password => password.Any(char.IsAsciiDigit)),
        new(
            "PasswordRequiresPunctuation",
            "Password must contain at least one special character (for example ! @ # $ %).",
            password => password.Any(IsAsciiPunctuation)),
    ];

    /// <summary>
    /// True for the 32 printable ASCII characters that are neither letters nor digits:
    /// <c>!"#$%&amp;'()*+,-./:;&lt;=&gt;?@[\]^_`{|}~</c>. A space is not one of them, and neither is any
    /// other whitespace or any non-ASCII symbol.
    /// </summary>
    public static bool IsAsciiPunctuation(char character) =>
        character is > ' ' and <= '~' && !char.IsAsciiLetterOrDigit(character);
}
