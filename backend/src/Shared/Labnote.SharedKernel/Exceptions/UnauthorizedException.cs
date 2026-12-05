namespace Labnote.SharedKernel.Exceptions;

/// <summary>
/// Thrown when the caller could not be authenticated.
/// </summary>
public class UnauthorizedException(string message) : Exception(message);
