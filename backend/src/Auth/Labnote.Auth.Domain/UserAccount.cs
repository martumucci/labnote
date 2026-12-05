namespace Labnote.Auth.Domain;

/// <summary>
/// A registered user as the application sees it, independent of how identity is stored.
/// </summary>
public sealed record UserAccount(Guid Id, string Email);
