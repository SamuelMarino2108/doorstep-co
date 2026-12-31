namespace DoorstepCO.Core.Normalization;

/// <summary>
/// Words that join two roads when an address is only a crossing, e.g. "con" in "calle 100 con carrera 15".
/// </summary>
internal static class CrossingKeywords
{
    private const string And = "y";

    private static readonly HashSet<string> _connectors = new(StringComparer.Ordinal)
    {
        "con",
        "esquina",
        "esq",
    };

    /// <summary>
    /// Whether the token joins two roads. "Y" only does before a road type: otherwise it may be a road letter.
    /// </summary>
    public static bool IsConnector(IReadOnlyList<string> tokens, int position) =>
        position < tokens.Count
        && (_connectors.Contains(tokens[position])
            || (tokens[position] == And
                && position + 1 < tokens.Count
                && RoadTypeKeywords.TryGetRoadType(tokens[position + 1], out _)));
}
