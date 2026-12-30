using DoorstepCO.Core.Normalization;

namespace DoorstepCO.Core.Localities;

/// <summary>
/// Search for names of places in texts of normalized tokens separated by spaces.
/// </summary>
internal static class TokenPhrases
{
    private static readonly HashSet<string> _namedAfterPlaces = new(StringComparer.Ordinal)
    {
        "via",
        "cc",
        "comercial",
    };

    private static readonly string[] _cityOf = ["ciudad", "de"];

    /// <summary>
    /// What turns the name of a locality into another one: the city, or a neighborhood of another locality.
    /// </summary>
    private static readonly string[][] _otherNames = [["de", "bogota"], ["norte"], ["la", "nueva"]];

    /// <summary>
    /// Whether the text names a place. Roads, malls, buildings and neighborhoods called after it do not count
    /// ("avenida suba", "centro comercial santafe", "edificio kennedy"), and neither do longer names that are
    /// something else ("santa fe de bogota", "san cristobal norte", "candelaria la nueva").
    /// </summary>
    public static bool NamesPlace(string text, string place)
    {
        var tokens = text.Split(' ');
        var words = place.Split(' ');
        for (var start = 0; start + words.Length <= tokens.Length; start++)
        {
            var end = start + words.Length;
            if (tokens.AsSpan(start, words.Length).SequenceEqual(words)
                && !_otherNames.Any(rest => tokens.AsSpan(end).StartsWith(rest))
                && !IsNamedAfterPlace(tokens.AsSpan(0, start)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNamedAfterPlace(ReadOnlySpan<string> before)
    {
        if (before.EndsWith(_cityOf))
        {
            before = before[..^_cityOf.Length];
        }

        return before.Length > 0
            && (_namedAfterPlaces.Contains(before[^1])
                || ComplementKeywords.IsResidential(before[^1])
                || (ComplementKeywords.TryGetComplementType(before[^1], out var complement)
                    && ComplementKeywords.TakesName(complement))
                || (RoadTypeKeywords.TryGetRoadType(before[^1], out var roadType)
                    && RoadTypeKeywords.CanBeNamed(roadType)));
    }
}
