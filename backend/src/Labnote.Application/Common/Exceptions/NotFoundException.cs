namespace Labnote.Application.Common.Exceptions;

/// <summary>
/// Thrown when a requested resource does not exist or is not accessible to the caller.
/// </summary>
public sealed class NotFoundException(string message) : Exception(message);
