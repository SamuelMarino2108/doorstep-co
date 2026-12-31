using DoorstepCO.Core.Parsing;

namespace DoorstepCO.Core.Normalization;

/// <summary>
/// Tokens that separate the road number from the cross number, e.g. "#" or "no" in "calle 59 no 80-12".
/// </summary>
internal static class PlateSeparatorKeywords
{
    private static readonly HashSet<string> _separators = new(StringComparer.Ordinal)
    {
        AddressTokenizer.NumberSign,
        "no",
        "nro",
        "n",
        "num",
        "numero",
    };

    public static bool IsPlateSeparator(string token) => _separators.Contains(token);

    /// <summary>
    /// Splits a road letter written together with the separator: "cno" in "calle 6cno. 82-25". A lone "n" is not
    /// split, because "an" may be two road letters.
    /// </summary>
    public static bool TrySplit(string token, out IReadOnlyList<string> parts)
    {
        var isJoined = token.Length > 2 && IsPlateSeparator(token[1..]);
        parts = isJoined ? [token[..1], token[1..]] : [];
        return isJoined;
    }
}
