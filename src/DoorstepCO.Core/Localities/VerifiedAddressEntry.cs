namespace DoorstepCO.Core.Localities;

/// <summary>
/// An address and the locality a person verified for it.
/// </summary>
/// <param name="Address">The raw address text.</param>
/// <param name="Locality">The verified locality.</param>
public sealed record VerifiedAddressEntry(string Address, Locality Locality);
