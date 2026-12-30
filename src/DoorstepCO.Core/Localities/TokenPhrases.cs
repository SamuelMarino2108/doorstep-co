namespace DoorstepCO.Core.Localities;

/// <summary>
/// Whole-word search in texts of normalized tokens separated by spaces.
/// </summary>
internal static class TokenPhrases
{
    public static bool Contains(string text, string phrase) =>
        $" {text} ".Contains($" {phrase} ", StringComparison.Ordinal);
}
