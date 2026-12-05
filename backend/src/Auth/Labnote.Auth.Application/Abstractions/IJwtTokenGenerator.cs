using Labnote.Auth.Domain;

namespace Labnote.Auth.Application.Abstractions;

/// <summary>
/// Issues signed access tokens. Implemented in the infrastructure layer.
/// </summary>
public interface IJwtTokenGenerator
{
    AccessToken Generate(UserAccount user);
}
