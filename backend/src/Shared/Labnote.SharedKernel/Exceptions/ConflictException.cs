namespace Labnote.SharedKernel.Exceptions;

/// <summary>
/// Thrown when a request cannot be carried out because it conflicts with what already exists.
/// </summary>
public class ConflictException(string message) : Exception(message);
