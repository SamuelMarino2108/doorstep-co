using System.Globalization;

namespace DoorstepCO.Core.Localities;

/// <summary>
/// Identifies a plate no matter how its address was written: "Carrera 11C # 22F-58 Sur" and "KR 11 C 22 F 58 S"
/// have the same key. Complements are not part of it.
/// </summary>
/// <param name="Road">Main road, e.g. "KR11C" or "CL31DBISA".</param>
/// <param name="Cross">Crossing road, e.g. "22F" or "33BIS".</param>
/// <param name="PlateNumber">Plate number.</param>
/// <param name="IsSouth">Whether Sur was written anywhere in the address.</param>
/// <param name="IsEast">Whether Este was written anywhere in the address.</param>
public sealed record AddressKey(string Road, string Cross, int PlateNumber, bool IsSouth, bool IsEast)
{
    internal const string Bis = "BIS";

    private const string Calle = "CL";
    private const string Carrera = "KR";
    private const string Diagonal = "DG";
    private const string Transversal = "TV";
    private const int Avenida68 = 68;

    /// <summary>
    /// Whether the main road runs like a calle, so its crossing roads are carreras.
    /// </summary>
    internal bool IsCalle =>
        Road.StartsWith(Calle, StringComparison.Ordinal) || Road.StartsWith(Diagonal, StringComparison.Ordinal);

    /// <summary>
    /// The main road without its type, e.g. "11C".
    /// </summary>
    internal string RoadDesignation => Road[Calle.Length..];

    /// <summary>
    /// The crossing road written as a main road, e.g. "CL22F".
    /// </summary>
    internal string CrossingRoad => (IsCalle ? Carrera : Calle) + Cross;

    /// <summary>
    /// The same crossing seen from the other road, or <see langword="null"/> for a diagonal or a transversal: a
    /// crossing road is written without its type, so its other side cannot be looked up.
    /// </summary>
    internal AddressKey? Reversed =>
        Road.StartsWith(Calle, StringComparison.Ordinal) || Road.StartsWith(Carrera, StringComparison.Ordinal)
            ? this with { Road = CrossingRoad, Cross = RoadDesignation }
            : null;

    /// <summary>
    /// Returns the keys an address may have. There are two for an avenida that does not say whether it is a calle
    /// or a carrera, and none for a road known only by its name.
    /// </summary>
    /// <param name="address">The parsed address.</param>
    /// <returns>The candidate keys, in a fixed order.</returns>
    public static IReadOnlyList<AddressKey> CandidatesFor(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.Road.Name is not null)
        {
            return [];
        }

        return [.. RoadTypesFor(address).Select(type => new AddressKey(
            type + Designation(address.Road),
            Designation(address.Cross),
            address.PlateNumber,
            HasQuadrant(address, Quadrant.Sur),
            HasQuadrant(address, Quadrant.Este)))];
    }

    private static string[] RoadTypesFor(Address address) => address.RoadType switch
    {
        RoadType.Calle or RoadType.AvenidaCalle => [Calle],
        RoadType.Carrera or RoadType.AvenidaCarrera => [Carrera],
        RoadType.Diagonal => [Diagonal],
        RoadType.Transversal => [Transversal],
        RoadType.Avenida when address.Road.Number == Avenida68 => [Carrera],
        RoadType.Avenida => [Calle, Carrera],
        _ => [],
    };

    private static string Designation(RoadNumber road) =>
        road.Number.ToString(CultureInfo.InvariantCulture)
        + road.Letter
        + road.SecondLetter
        + (road.IsBis ? Bis : string.Empty)
        + road.BisLetter;

    private static bool HasQuadrant(Address address, Quadrant quadrant) =>
        address.Road.Quadrant == quadrant || address.Cross.Quadrant == quadrant;
}
