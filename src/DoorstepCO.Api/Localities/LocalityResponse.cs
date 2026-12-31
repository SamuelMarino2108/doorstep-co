namespace DoorstepCO.Api.Localities;

/// <summary>
/// Result of reviewing the locality of an address.
/// </summary>
/// <param name="Correction">Locality, SOACHA or BOGOTA to use instead of the written one, or <see langword="null"/>.</param>
/// <param name="Alert">Alert to review, or <see langword="null"/>.</param>
public sealed record LocalityResponse(string? Correction, string? Alert);
