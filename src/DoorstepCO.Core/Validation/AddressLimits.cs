namespace DoorstepCO.Core.Validation;

/// <summary>
/// Plausible ranges for the numbers of an address in Bogotá. Values outside them are reported as issues, not
/// rejected. Calles (and diagonals) run up to 245 and carreras (and transversals) up to 160, Sur and Este included;
/// the crossing road is checked against the other axis.
/// </summary>
internal static class AddressLimits
{
    public const int MaxPlateNumber = 250;
    public const int MaxCalleNumber = 245;
    public const int MaxCarreraNumber = 160;

    /// <summary>
    /// Whether the road or the crossing road number is above the limit of its axis. A main road without a clear
    /// axis (avenida, autopista, circular, circunvalar) is checked against the calle limit, and so is its cross.
    /// </summary>
    public static bool IsRoadNumberOutOfRange(Address address)
    {
        var (maxRoad, maxCross) = address.RoadType switch
        {
            RoadType.Calle or RoadType.Diagonal or RoadType.AvenidaCalle => (MaxCalleNumber, MaxCarreraNumber),
            RoadType.Carrera or RoadType.Transversal or RoadType.AvenidaCarrera => (MaxCarreraNumber, MaxCalleNumber),
            _ => (MaxCalleNumber, MaxCalleNumber),
        };
        return address.Road.Number > maxRoad || address.Cross.Number > maxCross;
    }
}
