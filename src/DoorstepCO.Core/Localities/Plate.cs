namespace DoorstepCO.Core.Localities;

/// <summary>
/// An official plate at the crossing of two roads, with the locality it belongs to.
/// </summary>
/// <param name="Number">Plate number.</param>
/// <param name="IsSouth">Whether the address carries Sur.</param>
/// <param name="IsEast">Whether the address carries Este.</param>
/// <param name="Locality">Official locality of the plate.</param>
/// <param name="IsAmbiguous">Whether the same plate appears in more than one locality.</param>
/// <param name="PostalCode">Postal code of the plate, or <see langword="null"/> when it is not known.</param>
public sealed record Plate(
    int Number,
    bool IsSouth,
    bool IsEast,
    Locality Locality,
    bool IsAmbiguous = false,
    string? PostalCode = null);
