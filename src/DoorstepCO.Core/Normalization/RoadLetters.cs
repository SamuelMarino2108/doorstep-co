using System.Diagnostics.CodeAnalysis;

namespace DoorstepCO.Core.Normalization;

/// <summary>
/// One- or two-letter suffixes of a road number, e.g. "a" in "calle 59 a" or "ae" in "calle 44ae". Bogotá has no
/// roads with two letters, but they are read so that the validator can report them.
/// Tokens that are reserved for other keywords ("n" or "no" for "numero", "s" and "e" for quadrants) are never
/// road letters.
/// </summary>
internal static class RoadLetters
{
    private const int MaxLetters = 2;

    private const string N = "n";

    /// <summary>
    /// Reads the letters of a road. <paramref name="allowN"/> accepts "n" when it cannot stand for "numero".
    /// </summary>
    public static bool TryGetLetter(
        string token, [NotNullWhen(true)] out string? letter, bool allowN = false)
    {
        letter = null;
        if (token.Length is 0 or > MaxLetters
            || !token.All(char.IsAsciiLetterLower)
            || (PlateSeparatorKeywords.IsPlateSeparator(token) && !(allowN && token == N))
            || QuadrantKeywords.TryGetQuadrant(token, out _))
        {
            return false;
        }

        letter = token.ToUpperInvariant();
        return true;
    }
}
