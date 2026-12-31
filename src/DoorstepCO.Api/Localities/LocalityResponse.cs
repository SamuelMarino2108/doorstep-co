namespace DoorstepCO.Api.Localities;

/// <summary>
/// Result of reviewing the locality of an address.
/// </summary>
/// <param name="Correction">Locality, SOACHA or BOGOTA to use instead of the written one, or <see langword="null"/>.</param>
/// <param name="Alert">Alert to review, or <see langword="null"/>.</param>
/// <param name="PostalCode">Postal code of the address, or <see langword="null"/> when it is not known.</param>
public sealed record LocalityResponse(string? Correction, string? Alert, string? PostalCode);
