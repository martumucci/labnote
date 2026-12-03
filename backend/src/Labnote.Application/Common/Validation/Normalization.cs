namespace Labnote.Application.Common.Validation;

internal static class Normalization
{
    /// <summary>
    /// Trims a value the way the domain and the services do before using it, so a validator can check
    /// what will actually be kept. Usable inside rule expressions, where <c>?.</c> is not allowed.
    /// </summary>
    public static string? Trimmed(string? value) => value?.Trim();
}
