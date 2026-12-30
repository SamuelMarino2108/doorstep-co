namespace DoorstepCO.Api.Localities;

/// <summary>
/// A verified address, as listed by the API.
/// </summary>
/// <param name="Address">The raw address text.</param>
/// <param name="Locality">Name of its verified locality.</param>
public sealed record VerifiedAddressItem(string Address, string Locality);
