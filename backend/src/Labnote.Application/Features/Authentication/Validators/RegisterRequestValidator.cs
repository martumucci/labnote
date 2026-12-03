using FluentValidation;
using Labnote.Application.Features.Authentication.Dtos;
using static Labnote.Application.Common.Validation.Normalization;

namespace Labnote.Application.Features.Authentication.Validators;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        // Report only the first failure per field, so an empty value is not also reported as malformed or too short.
        RuleLevelCascadeMode = CascadeMode.Stop;

        // The email is checked after trimming, which is the value AuthService registers.
        // The rule expression is no longer a plain property, so the rule names its field explicitly.
        RuleFor(request => Trimmed(request.Email))
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(AuthConstraints.EmailMaxLength)
            .OverridePropertyName(nameof(RegisterRequest.Email));

        // The password is never trimmed: it is validated and stored exactly as typed.
        RuleFor(request => request.Password)
            .NotEmpty()
            .MinimumLength(AuthConstraints.PasswordMinLength)
            .MaximumLength(AuthConstraints.PasswordMaxLength);
    }
}
