namespace Labnote.Application.Features.Authentication.Dtos;

public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, UserResponse User);
