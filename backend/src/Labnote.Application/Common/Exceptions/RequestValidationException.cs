namespace Labnote.Application.Common.Exceptions;

/// <summary>
/// Thrown when a request fails validation. <see cref="Errors"/> maps each field name to its messages.
/// </summary>
public sealed class RequestValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("One or more validation errors occurred.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
