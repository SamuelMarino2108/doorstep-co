using DoorstepCO.Core.Parsing;

namespace DoorstepCO.Core.Localities;

/// <summary>
/// Written names of the localities: how they are read from a file and how they are written back.
/// </summary>
public static class LocalityNames
{
    /// <summary>Written instead of a locality when it is not known.</summary>
    public const string Bogota = "BOGOTA";

    /// <summary>Written instead of a locality when the address is in Soacha, a neighboring municipality.</summary>
    public const string Soacha = "SOACHA";

    private static readonly (Locality Locality, string Name)[] _names =
    [
        (Locality.Usaquen, "USAQUEN"),
        (Locality.Chapinero, "CHAPINERO"),
        (Locality.SantaFe, "SANTA FE"),
        (Locality.SanCristobal, "SAN CRISTOBAL"),
        (Locality.Usme, "USME"),
        (Locality.Tunjuelito, "TUNJUELITO"),
        (Locality.Bosa, "BOSA"),
        (Locality.Kennedy, "KENNEDY"),
        (Locality.Fontibon, "FONTIBON"),
        (Locality.Engativa, "ENGATIVA"),
        (Locality.Suba, "SUBA"),
        (Locality.BarriosUnidos, "BARRIOS UNIDOS"),
        (Locality.Teusaquillo, "TEUSAQUILLO"),
        (Locality.LosMartires, "LOS MARTIRES"),
        (Locality.AntonioNarino, "ANTONIO NARINO"),
        (Locality.PuenteAranda, "PUENTE ARANDA"),
        (Locality.LaCandelaria, "CANDELARIA"),
        (Locality.RafaelUribeUribe, "RAFAEL URIBE URIBE"),
        (Locality.CiudadBolivar, "CIUDAD BOLIVAR"),
        (Locality.Sumapaz, "SUMAPAZ"),
    ];

    private static readonly (Locality Locality, string Name)[] _aliases =
    [
        (Locality.LaCandelaria, "LA CANDELARIA"),
        (Locality.RafaelUribeUribe, "RAFAEL URIBE"),
        (Locality.LosMartires, "MARTIRES"),
        (Locality.SantaFe, "SANTAFE"),
    ];

    private static readonly Dictionary<Locality, string> _nameByLocality =
        _names.ToDictionary(entry => entry.Locality, entry => entry.Name);

    private static readonly Dictionary<string, Locality> _localityByName =
        _names.Concat(_aliases).ToDictionary(entry => entry.Name, entry => entry.Locality, StringComparer.Ordinal);

    private static readonly (Locality Locality, string Phrase)[] _phrases =
        _names.Concat(_aliases).Select(entry => (entry.Locality, entry.Name.ToLowerInvariant())).ToArray();

    /// <summary>
    /// Returns the name in uppercase and without accents, e.g. "LOS MARTIRES".
    /// </summary>
    /// <param name="locality">The locality to name.</param>
    /// <returns>The name written in output files.</returns>
    public static string For(Locality locality) =>
        _nameByLocality.TryGetValue(locality, out var name)
            ? name
            : throw new ArgumentOutOfRangeException(nameof(locality), locality, "Unknown locality.");

    /// <summary>
    /// Reads the name of a locality, ignoring case, accents and extra spaces.
    /// </summary>
    /// <param name="text">The written name, e.g. "Los Mártires".</param>
    /// <param name="locality">The locality, when the name is known.</param>
    /// <returns><see langword="false"/> for blank or unknown names, including "BOGOTA".</returns>
    public static bool TryParse(string? text, out Locality locality) =>
        _localityByName.TryGetValue(
            string.Join(' ', AddressTokenizer.Tokenize(text ?? string.Empty)).ToUpperInvariant(), out locality);

    /// <summary>
    /// Localities named in a text of normalized tokens separated by spaces.
    /// </summary>
    internal static IEnumerable<Locality> FindIn(string normalizedText) =>
        _phrases
            .Where(entry => TokenPhrases.NamesPlace(normalizedText, entry.Phrase))
            .Select(entry => entry.Locality)
            .Distinct();
}
