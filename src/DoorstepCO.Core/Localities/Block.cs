namespace DoorstepCO.Core.Localities;

/// <summary>
/// A stretch of a road that starts at a crossing and has official plates.
/// </summary>
/// <param name="Cross">Crossing road, written as in <see cref="AddressKey"/>.</param>
/// <param name="IsSouth">Whether its addresses carry Sur.</param>
/// <param name="IsEast">Whether its addresses carry Este.</param>
/// <param name="Locality">Locality of most of its plates.</param>
public sealed record Block(string Cross, bool IsSouth, bool IsEast, Locality Locality);
