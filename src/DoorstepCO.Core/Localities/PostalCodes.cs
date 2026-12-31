using System.Globalization;

namespace DoorstepCO.Core.Localities;

/// <summary>
/// Reads the postal codes of Bogotá, e.g. "110111": 11 for the city, the code of the locality and the zone in it.
/// </summary>
internal static class PostalCodes
{
    private const string CityPrefix = "11";
    private const int Length = 6;
    private const int LocalityLength = 2;

    /// <summary>
    /// Whether a text is written like a postal code of Bogotá.
    /// </summary>
    public static bool IsValid(string code) =>
        code.Length == Length && code.StartsWith(CityPrefix, StringComparison.Ordinal) && code.All(char.IsAsciiDigit);

    /// <summary>
    /// Whether a postal code belongs to a locality.
    /// </summary>
    public static bool IsIn(string code, Locality locality) =>
        IsValid(code)
        && int.Parse(code.AsSpan(CityPrefix.Length, LocalityLength), NumberStyles.None, CultureInfo.InvariantCulture)
            == (int)locality;
}
