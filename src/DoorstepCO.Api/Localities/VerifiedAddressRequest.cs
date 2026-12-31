namespace DoorstepCO.Api.Localities;

/// <summary>
/// An address to add to the verified ones.
/// </summary>
/// <param name="Address">The raw address text.</param>
/// <param name="Locality">Its verified locality.</param>
/// <param name="PostalCode">Its postal code, or <see langword="null"/> when it is not known.</param>
public sealed record VerifiedAddressRequest(string? Address, string? Locality, string? PostalCode = null);
