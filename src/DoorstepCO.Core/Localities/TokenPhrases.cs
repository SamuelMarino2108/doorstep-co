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
    private static readonly string[] _ofBogota = ["de", "bogota"];

    /// <summary>
    /// Whether the text names a place. A road or a mall called after it ("avenida suba",
    /// "centro comercial santafe") does not count, and neither does the former name of the city ("santa fe de
    /// bogota").
    /// </summary>
    public static bool NamesPlace(string text, string place)
    {
        var tokens = text.Split(' ');
        var words = place.Split(' ');
        for (var start = 0; start + words.Length <= tokens.Length; start++)
        {
            var end = start + words.Length;
            if (tokens.AsSpan(start, words.Length).SequenceEqual(words)
                && !tokens.AsSpan(end).StartsWith(_ofBogota)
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
                || (RoadTypeKeywords.TryGetRoadType(before[^1], out var roadType)
                    && RoadTypeKeywords.CanBeNamed(roadType)));
    }
}
