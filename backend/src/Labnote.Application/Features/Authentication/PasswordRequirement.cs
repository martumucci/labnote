namespace Labnote.Application.Features.Authentication;

/// <summary>
/// One rule of the <see cref="PasswordPolicy"/>: what it checks and what to tell the user when it is not met.
/// </summary>
public sealed record PasswordRequirement(string Code, string Message, Func<string, bool> IsMet);
