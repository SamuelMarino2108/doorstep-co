namespace DoorstepCO.Core.Localities;

/// <summary>
/// Municipalities (lowercase, accent-free) that shipments to Bogotá are confused with. Names that are also
/// neighborhoods of Bogotá, such as Soledad, La Estrella or Armenia, are left out on purpose.
/// </summary>
internal static class MunicipalityKeywords
{
    private const string Soacha = "soacha";

    private static readonly string[] _municipalities =
    [
        Soacha,
        "chia",
        "cajica",
        "cota",
        "funza",
        "mosquera",
        "madrid",
        "facatativa",
        "zipaquira",
        "la calera",
        "sibate",
        "sopo",
        "tocancipa",
        "gachancipa",
        "tabio",
        "tenjo",
        "fusagasuga",
        "girardot",
        "medellin",
        "cali",
        "barranquilla",
        "cartagena",
        "bucaramanga",
        "cucuta",
        "pereira",
        "manizales",
        "ibague",
        "neiva",
        "villavicencio",
        "tunja",
    ];

    /// <summary>
    /// Whether a text of normalized tokens separated by spaces names one of the municipalities.
    /// </summary>
    public static bool AppearIn(string normalizedText) =>
        _municipalities.Any(municipality => TokenPhrases.NamesPlace(normalizedText, municipality));

    /// <summary>
    /// Whether a text of normalized tokens separated by spaces names Soacha.
    /// </summary>
    public static bool IsSoachaIn(string normalizedText) => TokenPhrases.NamesPlace(normalizedText, Soacha);
}
