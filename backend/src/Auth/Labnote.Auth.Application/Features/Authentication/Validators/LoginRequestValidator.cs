using FluentValidation;
using Labnote.Auth.Application.Features.Authentication.Dtos;

namespace Labnote.Auth.Application.Features.Authentication.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        // Only presence is checked: a malformed email or weak password is simply a failed login.
        RuleFor(request => request.Email).NotEmpty();
        RuleFor(request => request.Password).NotEmpty();
    }
}
