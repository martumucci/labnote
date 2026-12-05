using System.Text.RegularExpressions;
using FluentValidation;
using Labnote.Auth.Application.Features.Authentication.Dtos;
using Labnote.Auth.Domain;
using static Labnote.SharedKernel.Validation.Normalization;

namespace Labnote.Auth.Application.Features.Authentication.Validators;

public sealed partial class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public const string EmailRequiredMessage = "Email is required.";
    public const string EmailInvalidMessage = "Email must be a valid email address, such as name@example.com.";
    public const string PasswordRequiredMessage = "Password is required.";

    // Not a constant like the others: a constant string cannot be built from the numeric limit.
    public static readonly string EmailTooLongMessage =
        $"Email must be at most {AuthConstraints.EmailMaxLength} characters long.";

    // One run of the characters allowed in the part before the @. It includes +, so plus addressing works.
    private const string LocalAtom = @"[A-Za-z0-9!#$%&'*+\/=?^_`\{\|\}~\-]+";

    // One dot-separated part of the domain: letters, digits and hyphens, not starting or ending with a hyphen.
    private const string DomainLabel = @"[A-Za-z0-9](?:[A-Za-z0-9\-]{0,61}[A-Za-z0-9])?";

    /// <summary>
    /// The accepted email format, written so the same pattern also works as a JavaScript regular expression:
    /// <list type="bullet">
    /// <item>exactly one @, and no whitespace anywhere;</item>
    /// <item>before it, 1 to 64 characters: runs of <see cref="LocalAtom"/> separated by single dots;</item>
    /// <item>after it, one or more <see cref="DomainLabel"/>s, then an extension of 2 to 63 letters.</item>
    /// </list>
    /// </summary>
    public const string EmailPattern =
        $@"^(?=[^@]{{1,64}}@){LocalAtom}(?:\.{LocalAtom})*@(?:{DomainLabel}\.)+[A-Za-z]{{2,63}}$";

    public RegisterRequestValidator()
    {
        // The email is checked after trimming, which is the value AuthService registers. Only its first
        // failure is reported, so an empty value is not also reported as malformed.
        // The rule expression is no longer a plain property, so the rule names its field explicitly.
        RuleFor(request => Trimmed(request.Email))
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(EmailRequiredMessage)
            .MaximumLength(AuthConstraints.EmailMaxLength).WithMessage(EmailTooLongMessage)
            .Matches(EmailFormat()).WithMessage(EmailInvalidMessage)
            .OverridePropertyName(nameof(RegisterRequest.Email));

        // The password is never trimmed: it is validated and stored exactly as typed. Whitespace is a
        // legitimate password character, so only a null or empty password counts as missing.
        RuleFor(request => request.Password)
            .Must(password => !string.IsNullOrEmpty(password))
            .WithMessage(PasswordRequiredMessage);

        // One rule per requirement, none stopping the others: a password is told everything it is missing.
        When(request => !string.IsNullOrEmpty(request.Password), () =>
        {
            foreach (var requirement in PasswordPolicy.Requirements)
            {
                RuleFor(request => request.Password)
                    .Must(requirement.IsMet)
                    .WithMessage(requirement.Message);
            }
        });
    }

    [GeneratedRegex(EmailPattern)]
    private static partial Regex EmailFormat();
}
