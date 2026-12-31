namespace DoorstepCO.Core.Localities;

/// <summary>
/// An address with the locality, and maybe the postal code, that a person verified for it.
/// </summary>
/// <param name="Address">The raw address text.</param>
/// <param name="Locality">The verified locality.</param>
/// <param name="PostalCode">Its postal code, or <see langword="null"/> when it is not known.</param>
public sealed record VerifiedAddressEntry(string Address, Locality Locality, string? PostalCode = null);
