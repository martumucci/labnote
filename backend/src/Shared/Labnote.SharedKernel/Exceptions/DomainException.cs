namespace Labnote.SharedKernel.Exceptions;

/// <summary>
/// Thrown when an operation would violate a domain rule.
/// </summary>
public class DomainException(string message) : Exception(message);
