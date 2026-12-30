namespace DoorstepCO.Api.Localities;

/// <summary>
/// An address to add to the verified ones.
/// </summary>
/// <param name="Address">The raw address text.</param>
/// <param name="Locality">Its verified locality.</param>
public sealed record VerifiedAddressRequest(string? Address, string? Locality);
